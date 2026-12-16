using Microsoft.Data.SqlClient;
using PrintCraft.api.Controllers.SuperAdmin;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Services;

public sealed class CloudReplicationWorker : BackgroundService
{
    private static readonly (string Table, string Key)[] MasterTables = SuperAdminController.GetMasterSyncTables();
    private static readonly (string Table, string Key)[] TenantTables = SuperAdminController.GetTenantSyncTables();
    private readonly IConfiguration configuration;
    private readonly ILogger<CloudReplicationWorker> logger;

    public CloudReplicationWorker(IConfiguration configuration, ILogger<CloudReplicationWorker> logger)
    {
        this.configuration = configuration;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        List<ReplicationPair>? pairs = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (pairs == null)
                {
                    pairs = GetPairs();
                    foreach (var pair in pairs)
                        await EnsureOutboxAsync(pair.LocalConnectionString, pair.Tables, stoppingToken);
                }

                foreach (var pair in pairs)
                {
                    try
                    {
                        await ReplayPendingAsync(pair, stoppingToken);
                    }
                    catch (Exception exception) when (exception is SqlException or InvalidOperationException or TimeoutException or ArgumentException or AggregateException)
                    {
                        logger.LogWarning(exception, "Cloud replication replay failed for {LocalDatabase}; queued changes remain pending.", pair.LocalDatabase);
                    }
                }
            }
            catch (Exception exception) when (exception is SqlException or InvalidOperationException or TimeoutException or ArgumentException or AggregateException)
            {
                pairs = null;
                logger.LogError(exception, "Cloud replication outbox is unavailable; local database operations remain available and initialization will retry.");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    private List<ReplicationPair> GetPairs()
    {
        var master = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
        var pairs = new List<ReplicationPair>
        {
            new("PrintCraft_Local", master, GetMasterCloudConnectionString(), MasterTables)
        };
        for (var companyId = 1; companyId <= 3; companyId++)
        {
            var local = DatabaseBootstrapper.ResolveTenantConnectionString(master, companyId);
            var databaseName = new SqlConnectionStringBuilder(local).InitialCatalog;
            var expectedName = GetExpectedTenantDatabaseName(companyId);
            if (!string.Equals(databaseName, expectedName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Company " + companyId.ToString(System.Globalization.CultureInfo.InvariantCulture) + " is routed to unexpected local database '" + databaseName + "'; expected '" + expectedName + "'.");
            var cloudKey = companyId == 1 ? "TenantA_Cloud" : companyId == 2 ? "TenantB_Cloud" : "TenantC_Cloud";
            pairs.Add(new ReplicationPair(databaseName, local, configuration["CloudBackupConnections:" + cloudKey], TenantTables));
        }
        return pairs;
    }

    private string? GetMasterCloudConnectionString()
    {
        var connectionString = configuration["CloudBackupConnections:Master_Cloud"];
        return string.IsNullOrWhiteSpace(configuration["CloudBackupConnections:MasterCrm_Cloud"]) ? connectionString : configuration["CloudBackupConnections:MasterCrm_Cloud"];
    }

    private static string GetExpectedTenantDatabaseName(int companyId) => companyId switch
    {
        1 => "TenantA_Local",
        2 => "tenantB_local",
        3 => "tenantC_local",
        _ => throw new ArgumentOutOfRangeException(nameof(companyId))
    };

    private static async Task EnsureOutboxAsync(string connectionString, (string Table, string Key)[] tables, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        const string outboxSql = @"IF OBJECT_ID(N'dbo.PendingCloudSync',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PendingCloudSync
    (
        EventId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PendingCloudSync PRIMARY KEY,
        TableName SYSNAME NOT NULL,
        Operation VARCHAR(10) NOT NULL,
        KeyColumn SYSNAME NOT NULL,
        KeyValue NVARCHAR(450) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PendingCloudSync_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END;";
        await using (var command = new SqlCommand(outboxSql, connection))
            await command.ExecuteNonQueryAsync(cancellationToken);

        foreach (var table in tables)
        {
            var quotedTable = QuoteIdentifier(table.Table);
            var quotedKey = QuoteIdentifier(table.Key);
            var triggerName = "trg_PrintCraftCloudSync_" + table.Table;
            var checkSql = "SELECT CASE WHEN OBJECT_ID(N'dbo." + EscapeSqlLiteral(table.Table) + "',N'U') IS NOT NULL AND COL_LENGTH(N'dbo." + EscapeSqlLiteral(table.Table) + "',N'" + EscapeSqlLiteral(table.Key) + "') IS NOT NULL THEN 1 ELSE 0 END;";
            await using (var check = new SqlCommand(checkSql, connection))
            {
                if (Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken)) != 1) continue;
            }
            var triggerSql = "CREATE OR ALTER TRIGGER dbo." + QuoteIdentifier(triggerName) + " ON dbo." + quotedTable + " AFTER INSERT,UPDATE,DELETE AS " +
                "BEGIN SET NOCOUNT ON; " +
                "IF TRY_CONVERT(int,SESSION_CONTEXT(N'PrintCraftCloudSync'))=1 RETURN; " +
                "INSERT dbo.PendingCloudSync(TableName,Operation,KeyColumn,KeyValue) " +
                "SELECT N'" + EscapeSqlLiteral(table.Table) + "', 'Upsert', N'" + EscapeSqlLiteral(table.Key) + "', CONVERT(nvarchar(450),i." + quotedKey + ") FROM inserted AS i " +
                "UNION ALL SELECT N'" + EscapeSqlLiteral(table.Table) + "', 'Delete', N'" + EscapeSqlLiteral(table.Key) + "', CONVERT(nvarchar(450),d." + quotedKey + ") FROM deleted AS d " +
                "WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i." + quotedKey + "=d." + quotedKey + "); END;";
            await using var trigger = new SqlCommand(triggerSql, connection);
            await trigger.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task ReplayPendingAsync(ReplicationPair pair, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pair.CloudConnectionString)) return;
        await using var local = new SqlConnection(pair.LocalConnectionString);
        await local.OpenAsync(cancellationToken);
        long highWatermark;
        await using (var pending = new SqlCommand("SELECT ISNULL(MAX(EventId),0) FROM dbo.PendingCloudSync;", local))
            highWatermark = Convert.ToInt64(await pending.ExecuteScalarAsync(cancellationToken));
        if (highWatermark == 0) return;

        var events = new List<PendingCloudEvent>();
        const string pendingSql = "SELECT EventId,TableName,Operation,KeyColumn,KeyValue FROM dbo.PendingCloudSync WHERE EventId<=@HighWatermark ORDER BY EventId;";
        await using (var pending = new SqlCommand(pendingSql, local))
        {
            pending.Parameters.Add("@HighWatermark", System.Data.SqlDbType.BigInt).Value = highWatermark;
            await using var reader = await pending.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                events.Add(new PendingCloudEvent(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4)));
        }
        if (events.Any(item => !string.Equals(item.Operation, "Upsert", StringComparison.OrdinalIgnoreCase) && !string.Equals(item.Operation, "Delete", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Pending cloud queue contains an unsupported operation.");

        var cloudBuilder = new SqlConnectionStringBuilder(pair.CloudConnectionString)
        {
            ConnectTimeout = 5,
            Encrypt = true,
            TrustServerCertificate = true,
            PersistSecurityInfo = false
        };
        await SuperAdminController.SynchronizeDatabaseAsync(pair.LocalConnectionString, cloudBuilder.ConnectionString, pair.Tables, deleteMissingRows: false, cancellationToken: cancellationToken);

        var tableIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < pair.Tables.Length; index++) tableIndexes.Add(pair.Tables[index].Table, index);
        await using (var cloud = new SqlConnection(cloudBuilder.ConnectionString))
        {
            await cloud.OpenAsync(cancellationToken);
            await using (var marker = new SqlCommand("EXEC sys.sp_set_session_context @key=N'PrintCraftCloudSync',@value=1;", cloud))
                await marker.ExecuteNonQueryAsync(cancellationToken);

            foreach (var item in events.Where(item => string.Equals(item.Operation, "Delete", StringComparison.OrdinalIgnoreCase))
                         .OrderByDescending(item => tableIndexes.TryGetValue(item.TableName, out var index) ? index : -1)
                         .ThenBy(item => item.EventId))
            {
                if (!tableIndexes.TryGetValue(item.TableName, out var tableIndex) || !string.Equals(pair.Tables[tableIndex].Key, item.KeyColumn, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Pending cloud delete event does not match the database allowlist.");

                var table = pair.Tables[tableIndex];
                var existsSql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo." + QuoteIdentifier(table.Table) + " WHERE CONVERT(nvarchar(450)," + QuoteIdentifier(table.Key) + ")=@KeyValue) THEN 1 ELSE 0 END;";
                await using (var exists = new SqlCommand(existsSql, local))
                {
                    exists.Parameters.Add("@KeyValue", System.Data.SqlDbType.NVarChar, 450).Value = item.KeyValue;
                    if (Convert.ToInt32(await exists.ExecuteScalarAsync(cancellationToken)) != 0) continue;
                }

                var deleteSql = "DELETE dbo." + QuoteIdentifier(table.Table) + " WHERE CONVERT(nvarchar(450)," + QuoteIdentifier(table.Key) + ")=@KeyValue;";
                await using var delete = new SqlCommand(deleteSql, cloud);
                delete.Parameters.Add("@KeyValue", System.Data.SqlDbType.NVarChar, 450).Value = item.KeyValue;
                await delete.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        await using var clear = new SqlCommand("DELETE dbo.PendingCloudSync WHERE EventId<=@HighWatermark;", local);
        clear.Parameters.Add("@HighWatermark", System.Data.SqlDbType.BigInt).Value = highWatermark;
        await clear.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string QuoteIdentifier(string value) => "[" + value.Replace("]", "]]", StringComparison.Ordinal) + "]";
    private static string EscapeSqlLiteral(string value) => value.Replace("'", "''", StringComparison.Ordinal);

    private sealed record PendingCloudEvent(long EventId, string TableName, string Operation, string KeyColumn, string KeyValue);
    private sealed record ReplicationPair(string LocalDatabase, string LocalConnectionString, string? CloudConnectionString, (string Table, string Key)[] Tables);
}
