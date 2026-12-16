using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using System.Net.Http;
using System.Web.Script.Serialization;
using PrintCraftCrm.Services;

namespace PrintCraftCrm.Data
{
    public sealed class CloudTargetProbe
    {
        public string Target { get; set; }
        public bool IsConfigured { get; set; }
        public bool IsReachable { get; set; }
        public string Health { get; set; }
        public int? LatencyMs { get; set; }
        public long? LocalRows { get; set; }
        public long? CloudRows { get; set; }
        public DateTime? LastChecked { get; set; }
        public string Diagnostic { get; set; }
    }

    public sealed class CloudSyncService
    {
        private const string MasterServer = "";
        private const string MasterLogin = "";
        private const string TenantServer = "";
        private const string TenantLogin = "";
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("PrintCraft CRM cloud backup settings v1");
        private static readonly TableSpec[] MasterTables =
        {
            new TableSpec("Companies", "CompanyId"),
            new TableSpec("Devices", "DeviceId"),
            new TableSpec("CompanyDatabases", "CompanyDatabaseId")
        };
        private static readonly TableSpec[] TenantTables =
        {
            new TableSpec("Branches", "BranchId"),
            new TableSpec("Suppliers", "SupplierId"),
            new TableSpec("Users", "UserId"),
            new TableSpec("StaffUsers", "StaffUserId"),
            new TableSpec("Clients", "ClientId"),
            new TableSpec("Materials", "MaterialId"),
            new TableSpec("MaterialStockBatches", "BatchId"),
            new TableSpec("Promos", "PromoId"),
            new TableSpec("ServiceCatalog", "ServiceId"),
            new TableSpec("ClientTiers", "TierId"),
            new TableSpec("LoyaltyTiers", "LoyaltyTierId"),
            new TableSpec("Enquiries", "EnquiryId"),
            new TableSpec("PrintOrders", "PrintOrderId"),
            new TableSpec("MaterialOrderConsumptions", "PrintOrderId"),
            new TableSpec("PaymentTransactions", "PaymentTransactionId"),
            new TableSpec("Payments", "PaymentId"),
            new TableSpec("MaterialMovements", "MaterialMovementId"),
            new TableSpec("LoyaltyTransactions", "LoyaltyTransactionId"),
            new TableSpec("FeedbackComplaints", "FeedbackId"),
            new TableSpec("Equipment", "EquipmentId"),
            new TableSpec("VoidRefundRequests", "RequestId"),
            new TableSpec("CustomerNotifications", "NotificationId"),
            new TableSpec("BranchEquipmentStatus", "EquipmentName"),
            new TableSpec("TransactionOverrideRequests", "OverrideRequestId"),
            new TableSpec("BiRetentionActions", "ActionId"),
            new TableSpec("Subscriptions", "SubscriptionId"),
            new TableSpec("SubscriptionPlans", "PlanId"),
            new TableSpec("PlatformPolicies", "PolicyId"),
            new TableSpec("AuditLogs", "LogId")
        };
        public bool ConfigureIfNeeded(IWin32Window owner)
        {
            return false;
        }

        public List<CloudTargetProbe> ProbeCloudTargets()
        {
            throw new InvalidOperationException("Cloud probes must be requested through the authenticated local API.");
        }

        public List<CloudTargetProbe> ProbeCloudTargets(int companyId, int staffUserId)
        {
            var response = SendApiRequest("api/superadmin/health/cloud-sync", "GET", companyId, staffUserId, 6000);
            return ParseCloudTargetProbes(response);
        }

        public async Task<List<CloudTargetProbe>> ProbeCloudTargetsAsync(int companyId, int staffUserId, CancellationToken cancellationToken)
        {
            using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(6) })
            {
                client.DefaultRequestHeaders.Add("X-Company-Id", companyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                client.DefaultRequestHeaders.Add("X-Staff-User-Id", staffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                using (var response = await client.GetAsync(new Uri(LocalApiHost.GetApiBaseUri(), "api/superadmin/health/cloud-sync"), cancellationToken).ConfigureAwait(false))
                {
                    var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode)
                        throw new HttpRequestException("Cloud health API returned HTTP " + (int)response.StatusCode + ". " + content);
                    return ParseCloudTargetProbes(content);
                }
            }
        }

        private static List<CloudTargetProbe> ParseCloudTargetProbes(string response)
        {
            var rows = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(response);
            if (rows == null) throw new InvalidOperationException("The cloud health API returned an invalid response.");
            var probes = new List<CloudTargetProbe>();
            foreach (var item in rows)
            {
                var health = ReadJsonValue(item, "health");
                probes.Add(new CloudTargetProbe
                {
                    Target = ReadJsonValue(item, "pair"),
                    IsConfigured = !string.Equals(health, "Not configured", StringComparison.OrdinalIgnoreCase),
                    IsReachable = string.Equals(health, "Connected", StringComparison.OrdinalIgnoreCase),
                    Health = health,
                    LastChecked = DateTime.UtcNow,
                    LocalRows = ReadJsonLong(item, "localRows"),
                    CloudRows = ReadJsonLong(item, "cloudRows"),
                    Diagnostic = ReadJsonValue(item, "diagnostic")
                });
            }
            return probes;
        }

        private static string SendApiRequest(string relativePath, string method, int companyId, int staffUserId, int timeoutMilliseconds = 30000)
        {
            var request = (HttpWebRequest)WebRequest.Create(new Uri(LocalApiHost.GetApiBaseUri(), relativePath));
            request.Method = method;
            request.Timeout = timeoutMilliseconds;
            request.ReadWriteTimeout = timeoutMilliseconds;
            request.Headers["X-Company-Id"] = companyId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            request.Headers["X-Staff-User-Id"] = staffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase)) request.ContentLength = 0;
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                    return reader.ReadToEnd();
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null) throw new InvalidOperationException("The local cloud synchronization API is unavailable.", exception);
                using (response)
                using (var reader = new StreamReader(response.GetResponseStream()))
                    throw new InvalidOperationException("Cloud synchronization API returned HTTP " + (int)response.StatusCode + ": " + reader.ReadToEnd(), exception);
            }
        }

        private static string ReadJsonText(string json, string key)
        {
            var match = Regex.Match(json, "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*\\\"((?:\\\\.|[^\\\"\\\\])*)\\\"", RegexOptions.CultureInvariant);
            return match.Success ? match.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\n", "\n").Replace("\\r", "\r") : string.Empty;
        }

        private static long? ReadJsonLong(string json, string key)
        {
            var match = Regex.Match(json, "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*(-?\\d+)", RegexOptions.CultureInvariant);
            long value;
            return match.Success && long.TryParse(match.Groups[1].Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out value) ? (long?)value : null;
        }

        private static string ReadJsonValue(IDictionary<string, object> values, string key)
        {
            object value;
            return values.TryGetValue(key, out value) ? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
        }

        private static long? ReadJsonLong(IDictionary<string, object> values, string key)
        {
            object value;
            if (!values.TryGetValue(key, out value) || value == null) return null;
            long number;
            return long.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out number) ? (long?)number : null;
        }

        private static int ReadRowsProcessed(string response)
        {
            var rows = ReadJsonLong(response, "rowsProcessed");
            if (!rows.HasValue)
                throw new InvalidOperationException("The local API returned an invalid synchronization result.");
            return checked((int)rows.Value);
        }

        private static CloudTargetProbe ProbeCloudTarget(string target, string connectionString)
        {
            var probe = new CloudTargetProbe { Target = target, IsConfigured = true, Health = "Unreachable" };
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 5 };
                using (var connection = new SqlConnection(builder.ConnectionString))
                {
                    connection.Open();
                    using (var command = new SqlCommand("SELECT DB_NAME()", connection))
                        command.ExecuteScalar();
                }
                probe.IsReachable = true;
                probe.Health = "Healthy";
            }
            catch (SqlException exception)
            {
                probe.Diagnostic = "SQL " + exception.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + exception.Message;
            }
            finally
            {
                stopwatch.Stop();
                probe.LatencyMs = (int)Math.Min(int.MaxValue, stopwatch.ElapsedMilliseconds);
                probe.LastChecked = DateTime.UtcNow;
            }
            return probe;
        }

        public int SyncFromLocal()
        {
            return SyncFromLocal("system");
        }

        public int SyncFromLocal(string performedBy)
        {
            throw new InvalidOperationException("Cloud synchronization must be requested through the authenticated local API.");
        }

        public int SyncFromLocal(string performedBy, int companyId, int staffUserId)
        {
            return ReadRowsProcessed(SendApiRequest("api/superadmin/health/sync", "POST", companyId, staffUserId));
        }

        public int PullFromCloud(int companyId, int staffUserId)
        {
            return ReadRowsProcessed(SendApiRequest("api/superadmin/health/sync/pull", "POST", companyId, staffUserId));
        }

        public void StartPeriodicBackup()
        {
            throw new InvalidOperationException("Automatic full-database pushes are disabled; use the authenticated sync endpoint.");
        }

        public static string SettingsFilePath { get { return AppSettingsPath; } }

        private int SyncDatabase(string localConnectionString, string cloudConnectionString, TableSpec[] tables, string[] schema)
        {
            using (var local = new SqlConnection(localConnectionString))
            using (var cloud = new SqlConnection(cloudConnectionString))
            {
                local.Open();
                cloud.Open();
                foreach (var schemaStatement in schema)
                {
                    string statement = FrontDeskRepository.PrepareDynamicDdl(schemaStatement.Replace("PrintCraftBackup.", "dbo."));
                    using (var command = new SqlCommand(statement, cloud))
                    {
                        command.CommandTimeout = 60;
                        command.ExecuteNonQuery();
                    }
                }

                if (ReferenceEquals(tables, TenantTables))
                {
                    using (var command = new SqlCommand("IF OBJECT_ID(N'dbo.SubscriptionPlans',N'U') IS NULL CREATE TABLE dbo.SubscriptionPlans(PlanId INT NOT NULL CONSTRAINT PK_CloudSubscriptionPlans PRIMARY KEY,PlanTier NVARCHAR(40) NOT NULL,MonthlyPrice DECIMAL(12,2) NULL,SeatLimit INT NULL,Description NVARCHAR(250) NULL,IsActive BIT NULL); IF COL_LENGTH(N'dbo.Users',N'RequireTwoFactor') IS NULL ALTER TABLE dbo.Users ADD RequireTwoFactor BIT NULL; IF COL_LENGTH(N'dbo.Subscriptions',N'BillingCycle') IS NULL ALTER TABLE dbo.Subscriptions ADD BillingCycle NVARCHAR(20) NULL; IF COL_LENGTH(N'dbo.Subscriptions',N'SeatLimit') IS NULL ALTER TABLE dbo.Subscriptions ADD SeatLimit INT NULL;", cloud))
                    {
                        command.CommandTimeout = 60;
                        command.ExecuteNonQuery();
                    }
                }

                using (var transaction = cloud.BeginTransaction())
                {
                    try
                    {
                        DropLegacyBackupSchema(cloud, transaction);
                        var totalRows = 0;
                        foreach (var table in tables)
                        {
                            try
                            {
                                var data = ReadLocalTable(local, table);
                                UpsertTable(cloud, transaction, table, data);
                                totalRows += data.Rows.Count;
                            }
                            catch (Exception exception)
                            {
                                throw new InvalidOperationException("Cloud sync failed for table '" + table.Name + "'.", exception);
                            }
                        }
                        transaction.Commit();
                        return totalRows;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private static void DropLegacyBackupSchema(SqlConnection connection, SqlTransaction transaction)
        {
            var tables = new DataTable();
            using (var command = new SqlCommand("SELECT t.object_id,t.name FROM sys.tables t WHERE t.schema_id=SCHEMA_ID(N'PrintCraftBackup')", connection, transaction))
            using (var adapter = new SqlDataAdapter(command)) adapter.Fill(tables);
            foreach (DataRow table in tables.Rows)
                DropTable(connection, transaction, Convert.ToInt32(table["object_id"]), "PrintCraftBackup", Convert.ToString(table["name"]));

            using (var command = new SqlCommand("IF SCHEMA_ID(N'PrintCraftBackup') IS NOT NULL EXEC(N'DROP SCHEMA PrintCraftBackup')", connection, transaction))
                command.ExecuteNonQuery();
        }

        private static void DropTable(SqlConnection connection, SqlTransaction transaction, int tableId, string schemaName, string tableName)
        {
            var foreignKeys = new DataTable();
            using (var command = new SqlCommand("SELECT SCHEMA_NAME(parent.schema_id) AS SchemaName,parent.name AS TableName,fk.name AS ConstraintName FROM sys.foreign_keys fk INNER JOIN sys.tables parent ON parent.object_id=fk.parent_object_id WHERE fk.parent_object_id=@TableId OR fk.referenced_object_id=@TableId", connection, transaction))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.Add("@TableId", SqlDbType.Int).Value = tableId;
                adapter.Fill(foreignKeys);
            }
            foreach (DataRow foreignKey in foreignKeys.Rows)
            {
                var dropConstraint = "ALTER TABLE " + QuoteIdentifier(Convert.ToString(foreignKey["SchemaName"])) + "." + QuoteIdentifier(Convert.ToString(foreignKey["TableName"])) + " DROP CONSTRAINT " + QuoteIdentifier(Convert.ToString(foreignKey["ConstraintName"]));
                using (var command = new SqlCommand(dropConstraint, connection, transaction)) command.ExecuteNonQuery();
            }
            using (var command = new SqlCommand("DROP TABLE " + QuoteIdentifier(schemaName) + "." + QuoteIdentifier(tableName), connection, transaction)) command.ExecuteNonQuery();
        }

        private static string QuoteIdentifier(string value)
        {
            return "[" + value.Replace("]", "]]" ) + "]";
        }

        private static DataTable ReadLocalTable(SqlConnection connection, TableSpec table)
        {
            using (var command = new SqlCommand("SELECT * FROM dbo.[" + table.Name + "] ORDER BY [" + table.Key + "]", connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.CommandTimeout = 60;
                var result = new DataTable(table.Name);
                adapter.Fill(result);
                return result;
            }
        }

        private static void UpsertTable(SqlConnection connection, SqlTransaction transaction, TableSpec table, DataTable data)
        {
            EnsureCloudColumns(connection, transaction, table, data);
            var stagingName = "#PrintCraftBackup_" + table.Name;
            var stagingColumns = new StringBuilder();
            foreach (DataColumn column in data.Columns)
            {
                if (stagingColumns.Length > 0) stagingColumns.Append(",");
                stagingColumns.Append(QuoteIdentifier(column.ColumnName));
            }
            using (var create = new SqlCommand("SELECT TOP (0) " + stagingColumns + " INTO " + stagingName + " FROM dbo." + QuoteIdentifier(table.Name) + ";", connection, transaction))
            {
                create.CommandTimeout = 60;
                create.ExecuteNonQuery();
            }

            if (data.Rows.Count == 0) return;

            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.KeepIdentity, transaction))
            {
                bulkCopy.DestinationTableName = stagingName;
                bulkCopy.BulkCopyTimeout = 120;
                foreach (DataColumn column in data.Columns)
                    bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                bulkCopy.WriteToServer(data);
            }

            var columns = new StringBuilder();
            var values = new StringBuilder();
            var updates = new StringBuilder();
            foreach (DataColumn column in data.Columns)
            {
                if (columns.Length > 0) { columns.Append(","); values.Append(","); }
                columns.Append("[" + column.ColumnName + "]");
                values.Append("source.[" + column.ColumnName + "]");
                if (!string.Equals(column.ColumnName, table.Key, StringComparison.OrdinalIgnoreCase))
                {
                    if (updates.Length > 0) updates.Append(",");
                    updates.Append("target.[" + column.ColumnName + "]=source.[" + column.ColumnName + "]");
                }
            }

            var identityInsert = IsIdentityColumn(connection, transaction, table);
            var merge = (identityInsert ? "SET IDENTITY_INSERT dbo.[" + table.Name + "] ON; " : string.Empty) +
                "MERGE dbo.[" + table.Name + "] WITH (HOLDLOCK) AS target USING " + stagingName + " AS source " +
                "ON target.[" + table.Key + "]=source.[" + table.Key + "] " +
                "WHEN MATCHED THEN UPDATE SET " + updates + " " +
                "WHEN NOT MATCHED BY TARGET THEN INSERT (" + columns + ") VALUES (" + values + "); " +
                (identityInsert ? "SET IDENTITY_INSERT dbo.[" + table.Name + "] OFF;" : string.Empty);
            using (var command = new SqlCommand(merge, connection, transaction))
            {
                command.CommandTimeout = 120;
                command.ExecuteNonQuery();
            }
        }

        private static void EnsureCloudColumns(SqlConnection connection, SqlTransaction transaction, TableSpec table, DataTable data)
        {
            var destinationColumns = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var command = new SqlCommand("SELECT c.name FROM sys.columns c WHERE c.object_id=OBJECT_ID(@TableName)", connection, transaction))
            {
                command.Parameters.Add("@TableName", SqlDbType.NVarChar, 261).Value = "dbo." + table.Name;
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) destinationColumns.Add(reader.GetString(0));
            }

            foreach (DataColumn column in data.Columns)
            {
                if (destinationColumns.Contains(column.ColumnName)) continue;
                if (string.Equals(column.ColumnName, table.Key, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The cloud table '" + table.Name + "' is missing its key column '" + table.Key + "'.");

                var sqlType = SqlTypeFor(column.DataType);
                var statement = "ALTER TABLE dbo." + QuoteIdentifier(table.Name) + " ADD " + QuoteIdentifier(column.ColumnName) + " " + sqlType + " NULL;";
                using (var alter = new SqlCommand(statement, connection, transaction)) alter.ExecuteNonQuery();
            }
        }

        private static string SqlTypeFor(Type type)
        {
            if (type == typeof(string)) return "NVARCHAR(MAX)";
            if (type == typeof(bool)) return "BIT";
            if (type == typeof(byte)) return "TINYINT";
            if (type == typeof(short)) return "SMALLINT";
            if (type == typeof(int)) return "INT";
            if (type == typeof(long)) return "BIGINT";
            if (type == typeof(decimal)) return "DECIMAL(38,18)";
            if (type == typeof(float)) return "REAL";
            if (type == typeof(double)) return "FLOAT";
            if (type == typeof(DateTime)) return "DATETIME2";
            if (type == typeof(Guid)) return "UNIQUEIDENTIFIER";
            if (type == typeof(byte[])) return "VARBINARY(MAX)";
            if (type == typeof(TimeSpan)) return "TIME";
            if (type == typeof(DateTimeOffset)) return "DATETIMEOFFSET";
            throw new InvalidOperationException("Cloud sync does not support column type '" + type.FullName + "'.");
        }

        private static bool IsIdentityColumn(SqlConnection connection, SqlTransaction transaction, TableSpec table)
        {
            using (var command = new SqlCommand("SELECT ISNULL(COLUMNPROPERTY(OBJECT_ID(@TableName),@ColumnName,N'IsIdentity'),0)", connection, transaction))
            {
                command.Parameters.Add("@TableName", SqlDbType.NVarChar, 261).Value = "dbo." + table.Name;
                command.Parameters.Add("@ColumnName", SqlDbType.NVarChar, 128).Value = table.Key;
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        private static CloudSettings LoadSettings()
        {
            return null;
        }

        private static string ReadJsonString(string json, string key)
        {
            var match = Regex.Match(json, "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*\\\"((?:\\\\\\\\.|[^\\\"\\\\])*)\\\"", RegexOptions.CultureInvariant);
            if (!match.Success) throw new InvalidDataException("appsettings.json is missing CloudBackup:" + key + ".");
            return match.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private static string ValidateTarget(string connectionString, string server, string login)
        {
            SqlConnectionStringBuilder builder;
            try { builder = new SqlConnectionStringBuilder(connectionString); }
            catch (ArgumentException exception) { throw new InvalidDataException("A cloud connection string in appsettings.json is invalid.", exception); }
            if (string.IsNullOrWhiteSpace(builder.InitialCatalog) || !builder.DataSource.StartsWith(server, StringComparison.OrdinalIgnoreCase) || !string.Equals(builder.UserID, login, StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(builder.Password))
                throw new InvalidDataException("A cloud connection in appsettings.json does not match the configured PrintCraft cloud target.");
            builder.Encrypt = true;
            builder.TrustServerCertificate = true;
            builder.PersistSecurityInfo = false;
            return builder.ConnectionString;
        }

        private static string AppSettingsPath
        {
            get
            {
                var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
                while (directory != null)
                {
                    var candidate = Path.Combine(directory.FullName, "appsettings.json");
                    if (File.Exists(candidate)) return candidate;
                    directory = directory.Parent;
                }
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            }
        }

        private static void SaveSettings(string masterConnectionString, string tenantConnectionString)
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            Directory.CreateDirectory(directory);
            var contents = Encoding.UTF8.GetBytes(masterConnectionString + "\n" + tenantConnectionString);
            var encrypted = DpapiTransform(contents, true);
            var temporaryPath = SettingsPath + ".tmp";
            File.WriteAllBytes(temporaryPath, encrypted);
            if (File.Exists(SettingsPath)) File.Replace(temporaryPath, SettingsPath, null);
            else File.Move(temporaryPath, SettingsPath);
        }

        private static string SettingsPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintCraftCrm", "cloud-backup.bin"); }
        }

        private static byte[] DpapiTransform(byte[] data, bool protect)
        {
            var input = AllocateBlob(data);
            var entropy = AllocateBlob(Entropy);
            DataBlob output = new DataBlob();
            IntPtr description = IntPtr.Zero;
            try
            {
                var succeeded = protect
                    ? CryptProtectData(ref input, "PrintCraft CRM cloud backup", ref entropy, IntPtr.Zero, IntPtr.Zero, 1, out output)
                    : CryptUnprotectData(ref input, out description, ref entropy, IntPtr.Zero, IntPtr.Zero, 1, out output);
                if (!succeeded) throw new Win32Exception(Marshal.GetLastWin32Error());
                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, output.Size);
                return result;
            }
            finally
            {
                if (input.Data != IntPtr.Zero) Marshal.FreeHGlobal(input.Data);
                if (entropy.Data != IntPtr.Zero) Marshal.FreeHGlobal(entropy.Data);
                if (output.Data != IntPtr.Zero) LocalFree(output.Data);
                if (description != IntPtr.Zero) LocalFree(description);
                Array.Clear(data, 0, data.Length);
            }
        }

        private static DataBlob AllocateBlob(byte[] data)
        {
            var blob = new DataBlob { Size = data.Length, Data = Marshal.AllocHGlobal(data.Length) };
            Marshal.Copy(data, 0, blob.Data, data.Length);
            return blob;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DataBlob
        {
            public int Size;
            public IntPtr Data;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(ref DataBlob dataIn, string description, ref DataBlob optionalEntropy, IntPtr reserved, IntPtr prompt, int flags, out DataBlob dataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(ref DataBlob dataIn, out IntPtr description, ref DataBlob optionalEntropy, IntPtr reserved, IntPtr prompt, int flags, out DataBlob dataOut);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        private static void WriteErrorLog(Exception exception)
        {
            var path = Path.Combine(Path.GetDirectoryName(SettingsPath), "CloudBackupError.log");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.AppendAllText(path, DateTime.Now.ToString("s") + Environment.NewLine + exception + Environment.NewLine + Environment.NewLine);
        }

        private static void ClearErrorLog()
        {
            var path = Path.Combine(Path.GetDirectoryName(SettingsPath), "CloudBackupError.log");
            if (File.Exists(path)) File.Delete(path);
        }

        private static string BuildConnectionString(string server, string login, string database, string password)
        {
            if (string.IsNullOrWhiteSpace(database)) throw new ArgumentException("Cloud database name is required.");
            if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("Cloud password is required.");
            return new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = database.Trim(),
                UserID = login,
                Password = password,
                Encrypt = true,
                TrustServerCertificate = true,
                ConnectTimeout = 15,
                PersistSecurityInfo = false
            }.ConnectionString;
        }

        private static readonly string[] MasterSchema =
        {
            "SELECT 1;",
            "IF OBJECT_ID(N'PrintCraftBackup.Companies',N'U') IS NULL CREATE TABLE PrintCraftBackup.Companies (CompanyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudCompanies PRIMARY KEY,CompanyCode NVARCHAR(50) NOT NULL,CompanyName NVARCHAR(150) NOT NULL,IsActive BIT NOT NULL,CreatedAt DATETIME2 NOT NULL);",
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Companies_CompanyCode' AND object_id=OBJECT_ID(N'PrintCraftBackup.Companies')) CREATE UNIQUE INDEX UX_Companies_CompanyCode ON PrintCraftBackup.Companies(CompanyCode);",
            "IF OBJECT_ID(N'PrintCraftBackup.Devices',N'U') IS NULL CREATE TABLE PrintCraftBackup.Devices (DeviceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudDevices PRIMARY KEY,CompanyId INT NOT NULL,DeviceCode NVARCHAR(50) NOT NULL,DeviceName NVARCHAR(100) NOT NULL,IsActive BIT NOT NULL,CreatedAt DATETIME2 NOT NULL,CONSTRAINT FK_CloudDevices_Companies FOREIGN KEY(CompanyId) REFERENCES PrintCraftBackup.Companies(CompanyId));",
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Devices_DeviceCode' AND object_id=OBJECT_ID(N'PrintCraftBackup.Devices')) CREATE UNIQUE INDEX UX_Devices_DeviceCode ON PrintCraftBackup.Devices(DeviceCode);",
            "IF OBJECT_ID(N'PrintCraftBackup.CompanyDatabases',N'U') IS NULL CREATE TABLE PrintCraftBackup.CompanyDatabases (CompanyDatabaseId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudCompanyDatabases PRIMARY KEY,CompanyId INT NOT NULL,ServerName NVARCHAR(150) NOT NULL,DatabaseName NVARCHAR(100) NOT NULL,CredentialKey NVARCHAR(50) NOT NULL,IsActive BIT NOT NULL,CONSTRAINT FK_CloudCompanyDatabases_Companies FOREIGN KEY(CompanyId) REFERENCES PrintCraftBackup.Companies(CompanyId));"
        };

        private static readonly string[] TenantSchema =
        {
            "SELECT 1;",
            "IF OBJECT_ID(N'PrintCraftBackup.Branches',N'U') IS NULL CREATE TABLE PrintCraftBackup.Branches (BranchId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudBranches PRIMARY KEY,BranchCode NVARCHAR(20) NOT NULL,BranchName NVARCHAR(100) NOT NULL,Address NVARCHAR(250) NULL,ContactNumber NVARCHAR(30) NULL,ManagerName NVARCHAR(100) NULL,Status NVARCHAR(20) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudBranches_CreatedAt DEFAULT GETDATE()); IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Branches_BranchCode' AND object_id=OBJECT_ID(N'PrintCraftBackup.Branches')) CREATE UNIQUE INDEX UX_Branches_BranchCode ON PrintCraftBackup.Branches(BranchCode);",
            "IF OBJECT_ID(N'PrintCraftBackup.Suppliers',N'U') IS NULL CREATE TABLE PrintCraftBackup.Suppliers (SupplierId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudSuppliers PRIMARY KEY,SupplierName NVARCHAR(120) NOT NULL,ContactPerson NVARCHAR(100) NULL,Phone NVARCHAR(30) NULL,Email NVARCHAR(100) NULL,LeadTimeDays INT NOT NULL,Status NVARCHAR(20) NOT NULL);",
            "IF OBJECT_ID(N'PrintCraftBackup.Users',N'U') IS NULL CREATE TABLE PrintCraftBackup.Users (UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudUsers PRIMARY KEY,Username NVARCHAR(80) NOT NULL,PasswordHash NVARCHAR(255) NOT NULL,FullName NVARCHAR(120) NOT NULL,BranchId INT NULL,Role NVARCHAR(30) NOT NULL,IsActive BIT NOT NULL CONSTRAINT DF_CloudUsers_IsActive DEFAULT (1),CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudUsers_CreatedAt DEFAULT GETDATE(),EmailAddress NVARCHAR(150) NULL);",
            "IF COL_LENGTH(N'PrintCraftBackup.Users',N'EmailAddress') IS NULL ALTER TABLE PrintCraftBackup.Users ADD EmailAddress NVARCHAR(150) NULL; IF COL_LENGTH(N'PrintCraftBackup.Users',N'BranchId') IS NULL ALTER TABLE PrintCraftBackup.Users ADD BranchId INT NULL; IF COL_LENGTH(N'PrintCraftBackup.Users',N'Role') IS NULL ALTER TABLE PrintCraftBackup.Users ADD Role NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudUsers_Role_Migration DEFAULT N'Front Desk' WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.Users',N'IsActive') IS NULL ALTER TABLE PrintCraftBackup.Users ADD IsActive BIT NOT NULL CONSTRAINT DF_CloudUsers_IsActive_Migration DEFAULT (1) WITH VALUES;",
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Users_Username' AND object_id=OBJECT_ID(N'PrintCraftBackup.Users')) CREATE UNIQUE INDEX UX_Users_Username ON PrintCraftBackup.Users(Username); IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Users_Branches') ALTER TABLE PrintCraftBackup.Users ADD CONSTRAINT FK_Users_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId);",
            "IF OBJECT_ID(N'PrintCraftBackup.StaffUsers',N'U') IS NULL CREATE TABLE PrintCraftBackup.StaffUsers (StaffUserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudStaffUsers PRIMARY KEY,Username NVARCHAR(50) NOT NULL,PasswordHash NVARCHAR(255) NOT NULL,FirstName NVARCHAR(80) NOT NULL,MiddleName NVARCHAR(80) NULL,LastName NVARCHAR(80) NOT NULL,RoleName NVARCHAR(50) NOT NULL,IsActive BIT NOT NULL,IsArchived BIT NOT NULL CONSTRAINT DF_CloudStaffUsers_IsArchived DEFAULT (0),IsOnShift BIT NOT NULL CONSTRAINT DF_CloudStaffUsers_IsOnShift DEFAULT (0),CreatedAt DATETIME2 NOT NULL); IF COL_LENGTH(N'PrintCraftBackup.StaffUsers',N'IsArchived') IS NULL ALTER TABLE PrintCraftBackup.StaffUsers ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudStaffUsers_IsArchived_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.StaffUsers',N'IsOnShift') IS NULL ALTER TABLE PrintCraftBackup.StaffUsers ADD IsOnShift BIT NOT NULL CONSTRAINT DF_CloudStaffUsers_IsOnShift_Migration DEFAULT (0) WITH VALUES; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_StaffUsers_Username' AND object_id=OBJECT_ID(N'PrintCraftBackup.StaffUsers')) CREATE UNIQUE INDEX UX_StaffUsers_Username ON PrintCraftBackup.StaffUsers(Username);",
            "IF OBJECT_ID(N'dbo.Clients',N'U') IS NULL CREATE TABLE dbo.Clients (ClientId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudClients PRIMARY KEY,ClientCode NVARCHAR(50) NOT NULL,FirstName NVARCHAR(80) NOT NULL,MiddleName NVARCHAR(80) NULL,LastName NVARCHAR(80) NOT NULL,CompanyName NVARCHAR(150) NULL,ContactNumber NVARCHAR(50) NULL,EmailAddress NVARCHAR(150) NULL,Address NVARCHAR(300) NULL,LoyaltyPoints INT NOT NULL,IsActive BIT NOT NULL,CreatedAt DATETIME2 NOT NULL); IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Clients_ClientCode' AND object_id=OBJECT_ID(N'dbo.Clients')) CREATE UNIQUE INDEX UX_Clients_ClientCode ON dbo.Clients(ClientCode);",
            "IF OBJECT_ID(N'dbo.Materials',N'U') IS NULL CREATE TABLE dbo.Materials (MaterialId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudMaterials PRIMARY KEY,MaterialCode NVARCHAR(50) NOT NULL,MaterialName NVARCHAR(120) NOT NULL,Category NVARCHAR(80) NOT NULL,UnitOfMeasure NVARCHAR(30) NOT NULL,UnitCost DECIMAL(18,2) NOT NULL,QuantityOnHand DECIMAL(18,3) NOT NULL,ReorderLevel DECIMAL(18,2) NOT NULL,IsActive BIT NOT NULL,LastUpdatedAt DATETIME2 NOT NULL,BranchId INT NULL,CurrentStock DECIMAL(18,3) NOT NULL CONSTRAINT DF_CloudMaterials_CurrentStock DEFAULT (0),Unit NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudMaterials_Unit DEFAULT (N''),SupplierId INT NULL,IsArchived BIT NOT NULL CONSTRAINT DF_CloudMaterials_IsArchived DEFAULT (0)); IF COL_LENGTH(N'dbo.Materials',N'BranchId') IS NULL ALTER TABLE dbo.Materials ADD BranchId INT NULL; IF COL_LENGTH(N'dbo.Materials',N'CurrentStock') IS NULL ALTER TABLE dbo.Materials ADD CurrentStock DECIMAL(18,3) NOT NULL CONSTRAINT DF_CloudMaterials_CurrentStock_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.Materials',N'Unit') IS NULL ALTER TABLE dbo.Materials ADD Unit NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudMaterials_Unit_Migration DEFAULT (N'') WITH VALUES; IF COL_LENGTH(N'dbo.Materials',N'SupplierId') IS NULL ALTER TABLE dbo.Materials ADD SupplierId INT NULL; IF COL_LENGTH(N'dbo.Materials',N'IsArchived') IS NULL ALTER TABLE dbo.Materials ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudMaterials_IsArchived_Migration DEFAULT (0) WITH VALUES; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Materials') AND name=N'QuantityOnHand' AND scale<3) ALTER TABLE dbo.Materials ALTER COLUMN QuantityOnHand DECIMAL(18,3) NOT NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Materials') AND name=N'CurrentStock' AND scale<3) ALTER TABLE dbo.Materials ALTER COLUMN CurrentStock DECIMAL(18,3) NOT NULL; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Materials_MaterialCode' AND object_id=OBJECT_ID(N'dbo.Materials')) CREATE UNIQUE INDEX UX_Materials_MaterialCode ON dbo.Materials(MaterialCode);",
            "IF OBJECT_ID(N'dbo.MaterialStockBatches',N'U') IS NULL CREATE TABLE dbo.MaterialStockBatches (BatchId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudMaterialStockBatches PRIMARY KEY,BranchId INT NOT NULL,MaterialId INT NOT NULL,BatchCode NVARCHAR(100) NULL,SupplierReference NVARCHAR(150) NULL,ReceivedDate DATETIME2 NOT NULL,ExpiryDate DATE NULL,InitialQty DECIMAL(18,3) NOT NULL,RemainingQty DECIMAL(18,3) NOT NULL,UnitCost DECIMAL(18,4) NOT NULL,CreatedBy NVARCHAR(80) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudMaterialStockBatches_CreatedAt DEFAULT SYSUTCDATETIME()); IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_MaterialStockBatches_FIFO' AND object_id=OBJECT_ID(N'dbo.MaterialStockBatches')) CREATE INDEX IX_MaterialStockBatches_FIFO ON dbo.MaterialStockBatches(BranchId,MaterialId,ReceivedDate,BatchId) INCLUDE(ExpiryDate,RemainingQty,UnitCost,BatchCode);",
            "IF OBJECT_ID(N'dbo.Promos',N'U') IS NULL CREATE TABLE dbo.Promos (PromoId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudPromos PRIMARY KEY,PromoCode NVARCHAR(50) NOT NULL,Description NVARCHAR(250) NOT NULL,RetentionReason NVARCHAR(500) NULL,DiscountPercent DECIMAL(5,2) NOT NULL,IsActive BIT NOT NULL,CreatedAt DATETIME2 NOT NULL,DiscountType NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudPromos_DiscountType DEFAULT (N'Percent'),DiscountValue DECIMAL(12,2) NOT NULL CONSTRAINT DF_CloudPromos_DiscountValue DEFAULT (0),MinOrderAmount DECIMAL(12,2) NOT NULL CONSTRAINT DF_CloudPromos_MinOrderAmount DEFAULT (0),ExpiryDate DATETIME2 NULL); IF COL_LENGTH(N'dbo.Promos',N'DiscountType') IS NULL ALTER TABLE dbo.Promos ADD DiscountType NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudPromos_DiscountType_Migration DEFAULT (N'Percent') WITH VALUES; IF COL_LENGTH(N'dbo.Promos',N'DiscountValue') IS NULL ALTER TABLE dbo.Promos ADD DiscountValue DECIMAL(12,2) NOT NULL CONSTRAINT DF_CloudPromos_DiscountValue_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.Promos',N'MinOrderAmount') IS NULL ALTER TABLE dbo.Promos ADD MinOrderAmount DECIMAL(12,2) NOT NULL CONSTRAINT DF_CloudPromos_MinOrderAmount_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.Promos',N'ExpiryDate') IS NULL ALTER TABLE dbo.Promos ADD ExpiryDate DATETIME2 NULL; IF COL_LENGTH(N'dbo.Promos',N'RetentionReason') IS NULL ALTER TABLE dbo.Promos ADD RetentionReason NVARCHAR(500) NULL; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Promos_PromoCode' AND object_id=OBJECT_ID(N'dbo.Promos')) CREATE UNIQUE INDEX UX_Promos_PromoCode ON dbo.Promos(PromoCode);",
            "IF OBJECT_ID(N'dbo.Enquiries',N'U') IS NULL CREATE TABLE dbo.Enquiries (EnquiryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudEnquiries PRIMARY KEY,EnquiryCode NVARCHAR(50) NOT NULL,ClientId INT NOT NULL,ProductCategory NVARCHAR(80) NOT NULL,Specifications NVARCHAR(1000) NOT NULL,EstimatedCost DECIMAL(18,2) NOT NULL,Status NVARCHAR(30) NOT NULL,FollowUpDate DATETIME2 NULL,CreatedAt DATETIME2 NOT NULL,IsArchived BIT NOT NULL CONSTRAINT DF_CloudEnquiries_IsArchived DEFAULT (0),CONSTRAINT FK_CloudEnquiries_Clients FOREIGN KEY(ClientId) REFERENCES dbo.Clients(ClientId)); IF COL_LENGTH(N'dbo.Enquiries',N'IsArchived') IS NULL ALTER TABLE dbo.Enquiries ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudEnquiries_IsArchived_Migration DEFAULT (0) WITH VALUES; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Enquiries_EnquiryCode' AND object_id=OBJECT_ID(N'dbo.Enquiries')) CREATE UNIQUE INDEX UX_Enquiries_EnquiryCode ON dbo.Enquiries(EnquiryCode);",
            "IF OBJECT_ID(N'dbo.PrintOrders',N'U') IS NULL CREATE TABLE dbo.PrintOrders (PrintOrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudPrintOrders PRIMARY KEY,TicketNumber NVARCHAR(50) NOT NULL,ClientId INT NOT NULL,MaterialId INT NOT NULL,ProductCategory NVARCHAR(80) NOT NULL,Specifications NVARCHAR(1000) NOT NULL,WidthInches DECIMAL(10,2) NOT NULL,HeightInches DECIMAL(10,2) NOT NULL,Quantity INT NOT NULL,ArtworkNotes NVARCHAR(500) NOT NULL,Status NVARCHAR(30) NOT NULL,Subtotal DECIMAL(18,2) NOT NULL,DiscountAmount DECIMAL(18,2) NOT NULL,TotalAmount DECIMAL(18,2) NOT NULL,PaymentStatus NVARCHAR(20) NOT NULL,DueDate DATETIME2 NULL,CreatedAt DATETIME2 NOT NULL,CONSTRAINT FK_CloudPrintOrders_Clients FOREIGN KEY(ClientId) REFERENCES dbo.Clients(ClientId),CONSTRAINT FK_CloudPrintOrders_Materials FOREIGN KEY(MaterialId) REFERENCES dbo.Materials(MaterialId)); IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_PrintOrders_TicketNumber' AND object_id=OBJECT_ID(N'dbo.PrintOrders')) CREATE UNIQUE INDEX UX_PrintOrders_TicketNumber ON dbo.PrintOrders(TicketNumber);",
            "IF OBJECT_ID(N'dbo.MaterialOrderConsumptions',N'U') IS NULL CREATE TABLE dbo.MaterialOrderConsumptions (PrintOrderId INT NOT NULL CONSTRAINT PK_CloudMaterialOrderConsumptions PRIMARY KEY,BranchId INT NOT NULL,MaterialId INT NOT NULL,Quantity DECIMAL(18,3) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudMaterialOrderConsumptions_CreatedAt DEFAULT SYSUTCDATETIME());",
            "IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'EquipmentName') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD EquipmentName NVARCHAR(100) NULL; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'ArtworkFilePath') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD ArtworkFilePath NVARCHAR(1000) NULL; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'ProductionNotes') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD ProductionNotes NVARCHAR(1000) NULL; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'ProductionStatus') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD ProductionStatus NVARCHAR(40) NULL CONSTRAINT DF_CloudPrintOrders_ProductionStatus DEFAULT N'Queued' WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'IsArchived') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudPrintOrders_IsArchived DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'UpdatedAt') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudPrintOrders_UpdatedAt DEFAULT GETDATE() WITH VALUES;",
            "IF COL_LENGTH(N'dbo.PrintOrders',N'CreatedByStaffUserId') IS NULL ALTER TABLE dbo.PrintOrders ADD CreatedByStaffUserId INT NULL; IF COL_LENGTH(N'dbo.PrintOrders',N'ProductionStaffUserId') IS NULL ALTER TABLE dbo.PrintOrders ADD ProductionStaffUserId INT NULL; IF COL_LENGTH(N'dbo.PrintOrders',N'ProductionStartedAt') IS NULL ALTER TABLE dbo.PrintOrders ADD ProductionStartedAt DATETIME2 NULL; IF COL_LENGTH(N'dbo.PrintOrders',N'ProductionCompletedAt') IS NULL ALTER TABLE dbo.PrintOrders ADD ProductionCompletedAt DATETIME2 NULL; IF COL_LENGTH(N'dbo.PrintOrders',N'ReworkCount') IS NULL ALTER TABLE dbo.PrintOrders ADD ReworkCount INT NOT NULL CONSTRAINT DF_CloudPrintOrders_ReworkCount DEFAULT (0) WITH VALUES;",
            "IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'BranchId') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD BranchId INT NULL; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'AssignedEquipment') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD AssignedEquipment NVARCHAR(100) NULL; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'HoldReason') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD HoldReason NVARCHAR(250) NULL; IF COL_LENGTH(N'PrintCraftBackup.PrintOrders',N'AssignedStaffId') IS NULL ALTER TABLE PrintCraftBackup.PrintOrders ADD AssignedStaffId INT NULL;",
            "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.PrintOrders') AND name=N'ProductionStatus' AND max_length<80) ALTER TABLE PrintCraftBackup.PrintOrders ALTER COLUMN ProductionStatus NVARCHAR(40) NULL;",
            "UPDATE PrintCraftBackup.PrintOrders SET AssignedEquipment=EquipmentName WHERE AssignedEquipment IS NULL AND EquipmentName IS NOT NULL; UPDATE PrintCraftBackup.PrintOrders SET HoldReason=LEFT(ProductionNotes,250) WHERE HoldReason IS NULL AND ProductionStatus=N'Flagged - File Issue' AND ProductionNotes IS NOT NULL;",
            "UPDATE PrintCraftBackup.PrintOrders SET Status=ProductionStatus WHERE ProductionStatus IN (N'Queued',N'Printing') AND Status IN (N'Pending',N'In Production',N'In Progress',N'Printing') AND ISNULL(IsArchived,0)=0;",
            "IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_PrintOrders_Branches') ALTER TABLE PrintCraftBackup.PrintOrders ADD CONSTRAINT FK_PrintOrders_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId); IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_PrintOrders_Users_AssignedStaff') ALTER TABLE PrintCraftBackup.PrintOrders ADD CONSTRAINT FK_PrintOrders_Users_AssignedStaff FOREIGN KEY (AssignedStaffId) REFERENCES PrintCraftBackup.Users(UserId);",
            "IF OBJECT_ID(N'dbo.PaymentTransactions',N'U') IS NULL CREATE TABLE dbo.PaymentTransactions (PaymentTransactionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudPaymentTransactions PRIMARY KEY,InvoiceNumber NVARCHAR(50) NOT NULL,PrintOrderId INT NOT NULL,PromoId INT NULL,Subtotal DECIMAL(18,2) NOT NULL,PromoDiscount DECIMAL(18,2) NOT NULL,LoyaltyPointsRedeemed INT NOT NULL,NetTotal DECIMAL(18,2) NOT NULL,AmountPaid DECIMAL(18,2) NOT NULL,ChangeAmount DECIMAL(18,2) NOT NULL,BalanceRemaining DECIMAL(18,2) NOT NULL,PaymentMethod NVARCHAR(30) NOT NULL,PaidAt DATETIME2 NOT NULL,InvoiceStatus NVARCHAR(20) NULL,IsArchived BIT NOT NULL CONSTRAINT DF_CloudPaymentTransactions_IsArchived DEFAULT (0),BillingNotes NVARCHAR(1000) NULL,CONSTRAINT FK_CloudPayments_PrintOrders FOREIGN KEY(PrintOrderId) REFERENCES dbo.PrintOrders(PrintOrderId),CONSTRAINT FK_CloudPayments_Promos FOREIGN KEY(PromoId) REFERENCES dbo.Promos(PromoId)); IF COL_LENGTH(N'dbo.PaymentTransactions',N'InvoiceStatus') IS NULL ALTER TABLE dbo.PaymentTransactions ADD InvoiceStatus NVARCHAR(20) NULL; IF COL_LENGTH(N'dbo.PaymentTransactions',N'IsArchived') IS NULL ALTER TABLE dbo.PaymentTransactions ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudPaymentTransactions_IsArchived_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.PaymentTransactions',N'BillingNotes') IS NULL ALTER TABLE dbo.PaymentTransactions ADD BillingNotes NVARCHAR(1000) NULL; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_PaymentTransactions_InvoiceNumber' AND object_id=OBJECT_ID(N'dbo.PaymentTransactions')) CREATE UNIQUE INDEX UX_PaymentTransactions_InvoiceNumber ON dbo.PaymentTransactions(InvoiceNumber);",
            "IF OBJECT_ID(N'dbo.FeedbackComplaints',N'U') IS NULL CREATE TABLE dbo.FeedbackComplaints (FeedbackId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudFeedbackComplaints PRIMARY KEY,TicketNumber NVARCHAR(50) NOT NULL,ClientId INT NOT NULL,PrintOrderId INT NULL,Type NVARCHAR(30) NOT NULL,Subject NVARCHAR(150) NOT NULL,Message NVARCHAR(1000) NOT NULL,ResolutionStatus NVARCHAR(30) NOT NULL,CreatedAt DATETIME2 NOT NULL,IsArchived BIT NOT NULL CONSTRAINT DF_CloudFeedbackComplaints_IsArchived DEFAULT (0),ResolutionNotes NVARCHAR(MAX) NULL,CONSTRAINT FK_CloudFeedback_Clients FOREIGN KEY(ClientId) REFERENCES dbo.Clients(ClientId),CONSTRAINT FK_CloudFeedback_PrintOrders FOREIGN KEY(PrintOrderId) REFERENCES dbo.PrintOrders(PrintOrderId)); IF COL_LENGTH(N'dbo.FeedbackComplaints',N'IsArchived') IS NULL ALTER TABLE dbo.FeedbackComplaints ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudFeedbackComplaints_IsArchived_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.FeedbackComplaints',N'ResolutionNotes') IS NULL ALTER TABLE dbo.FeedbackComplaints ADD ResolutionNotes NVARCHAR(MAX) NULL;",
            "IF COL_LENGTH(N'dbo.FeedbackComplaints',N'IsEscalated') IS NULL ALTER TABLE dbo.FeedbackComplaints ADD IsEscalated BIT NOT NULL CONSTRAINT DF_CloudFeedbackComplaints_IsEscalated DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.FeedbackComplaints',N'ResolutionOwnerStaffUserId') IS NULL ALTER TABLE dbo.FeedbackComplaints ADD ResolutionOwnerStaffUserId INT NULL;",
            "IF COL_LENGTH(N'dbo.FeedbackComplaints',N'BranchId') IS NULL ALTER TABLE dbo.FeedbackComplaints ADD BranchId INT NULL;",
            "UPDATE f SET BranchId=COALESCE((SELECT TOP (1) o.BranchId FROM dbo.PrintOrders o WHERE o.PrintOrderId=f.PrintOrderId),(SELECT TOP (1) BranchId FROM dbo.Branches WHERE BranchCode=N'MAIN')) FROM dbo.FeedbackComplaints f WHERE f.BranchId IS NULL;",
            "IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_FeedbackComplaints_Branches') ALTER TABLE dbo.FeedbackComplaints ADD CONSTRAINT FK_FeedbackComplaints_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId);",
            "IF OBJECT_ID(N'PrintCraftBackup.CustomerNotifications',N'U') IS NULL CREATE TABLE PrintCraftBackup.CustomerNotifications (NotificationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudCustomerNotifications PRIMARY KEY,ClientId INT NOT NULL,ReferenceCode NVARCHAR(50) NOT NULL,TicketNumber NVARCHAR(40) NULL,ClientName NVARCHAR(120) NULL,Channel NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudCustomerNotifications_Channel DEFAULT N'Email',Message NVARCHAR(MAX) NOT NULL,SentBy NVARCHAR(80) NULL,SentAt DATETIME2 NOT NULL CONSTRAINT DF_CloudCustomerNotifications_SentAt DEFAULT GETDATE(),RecipientEmail NVARCHAR(150) NULL,Subject NVARCHAR(150) NULL,DeliveryStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudCustomerNotifications_DeliveryStatus DEFAULT N'Sent',CONSTRAINT FK_CloudNotifications_Clients FOREIGN KEY(ClientId) REFERENCES PrintCraftBackup.Clients(ClientId));",
            "IF COL_LENGTH(N'PrintCraftBackup.CustomerNotifications',N'TicketNumber') IS NULL ALTER TABLE PrintCraftBackup.CustomerNotifications ADD TicketNumber NVARCHAR(40) NULL; IF COL_LENGTH(N'PrintCraftBackup.CustomerNotifications',N'ClientName') IS NULL ALTER TABLE PrintCraftBackup.CustomerNotifications ADD ClientName NVARCHAR(120) NULL; IF COL_LENGTH(N'PrintCraftBackup.CustomerNotifications',N'SentBy') IS NULL ALTER TABLE PrintCraftBackup.CustomerNotifications ADD SentBy NVARCHAR(80) NULL; IF COL_LENGTH(N'PrintCraftBackup.CustomerNotifications',N'RecipientEmail') IS NULL ALTER TABLE PrintCraftBackup.CustomerNotifications ADD RecipientEmail NVARCHAR(150) NULL; IF COL_LENGTH(N'PrintCraftBackup.CustomerNotifications',N'Subject') IS NULL ALTER TABLE PrintCraftBackup.CustomerNotifications ADD Subject NVARCHAR(150) NULL; IF COL_LENGTH(N'PrintCraftBackup.CustomerNotifications',N'DeliveryStatus') IS NULL ALTER TABLE PrintCraftBackup.CustomerNotifications ADD DeliveryStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudCustomerNotifications_DeliveryStatus_Migration DEFAULT N'Sent' WITH VALUES; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND name=N'Message' AND max_length<>-1) ALTER TABLE PrintCraftBackup.CustomerNotifications ALTER COLUMN Message NVARCHAR(MAX) NOT NULL; IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.CustomerNotifications'),N'Channel',N'ColumnId')) ALTER TABLE PrintCraftBackup.CustomerNotifications ADD CONSTRAINT DF_CloudCustomerNotifications_Channel_Migration DEFAULT N'Email' FOR Channel; IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.CustomerNotifications'),N'DeliveryStatus',N'ColumnId')) ALTER TABLE PrintCraftBackup.CustomerNotifications ADD CONSTRAINT DF_CloudCustomerNotifications_DeliveryStatus_Migration DEFAULT N'Sent' FOR DeliveryStatus;",
            "DECLARE @CloudChannelDefault sysname; SELECT TOP (1) @CloudChannelDefault=name FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.CustomerNotifications'),N'Channel',N'ColumnId'); IF @CloudChannelDefault IS NOT NULL AND @CloudChannelDefault<>N'DF_CloudCustomerNotifications_Channel' AND @CloudChannelDefault<>N'DF_CloudCustomerNotifications_Channel_Migration' EXEC(N'ALTER TABLE PrintCraftBackup.CustomerNotifications DROP CONSTRAINT '+QUOTENAME(@CloudChannelDefault)); IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.CustomerNotifications'),N'Channel',N'ColumnId')) ALTER TABLE PrintCraftBackup.CustomerNotifications ADD CONSTRAINT DF_CloudCustomerNotifications_Channel_Migration DEFAULT N'Email' FOR Channel; DECLARE @CloudDeliveryDefault sysname; SELECT TOP (1) @CloudDeliveryDefault=name FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.CustomerNotifications'),N'DeliveryStatus',N'ColumnId'); IF @CloudDeliveryDefault IS NOT NULL AND @CloudDeliveryDefault<>N'DF_CloudCustomerNotifications_DeliveryStatus' AND @CloudDeliveryDefault<>N'DF_CloudCustomerNotifications_DeliveryStatus_Migration' EXEC(N'ALTER TABLE PrintCraftBackup.CustomerNotifications DROP CONSTRAINT '+QUOTENAME(@CloudDeliveryDefault)); IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.CustomerNotifications') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.CustomerNotifications'),N'DeliveryStatus',N'ColumnId')) ALTER TABLE PrintCraftBackup.CustomerNotifications ADD CONSTRAINT DF_CloudCustomerNotifications_DeliveryStatus_Migration DEFAULT N'Sent' FOR DeliveryStatus;",
            "IF OBJECT_ID(N'dbo.BranchEquipmentStatus',N'U') IS NULL CREATE TABLE dbo.BranchEquipmentStatus (EquipmentName NVARCHAR(100) NOT NULL PRIMARY KEY,MachineStatus NVARCHAR(30) NOT NULL,DownReason NVARCHAR(500) NULL,UpdatedAt DATETIME2 NOT NULL,UpdatedByStaffUserId INT NULL);",
            "IF OBJECT_ID(N'dbo.TransactionOverrideRequests',N'U') IS NULL CREATE TABLE dbo.TransactionOverrideRequests (OverrideRequestId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudOverrideRequests PRIMARY KEY,PaymentTransactionId INT NOT NULL,RequestType NVARCHAR(20) NOT NULL,TicketNumber NVARCHAR(50) NOT NULL,InvoiceNumber NVARCHAR(50) NOT NULL,Amount DECIMAL(18,2) NOT NULL,RequestedBy NVARCHAR(100) NOT NULL,Reason NVARCHAR(1000) NOT NULL,RequestStatus NVARCHAR(20) NOT NULL,ManagerOverrideNote NVARCHAR(1000) NULL,ReviewedByStaffUserId INT NULL,RequestedAt DATETIME2 NOT NULL,ReviewedAt DATETIME2 NULL);",
            "IF OBJECT_ID(N'PrintCraftBackup.Equipment',N'U') IS NOT NULL AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND name=N'BranchId' AND is_nullable=0) BEGIN IF EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Equipment_Branch_Machine' AND object_id=OBJECT_ID(N'PrintCraftBackup.Equipment')) DROP INDEX UX_Equipment_Branch_Machine ON PrintCraftBackup.Equipment; DECLARE @CloudEquipmentBranchFk sysname; SELECT TOP (1) @CloudEquipmentBranchFk=f.name FROM sys.foreign_keys f INNER JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=f.object_id INNER JOIN sys.columns c ON c.object_id=fc.parent_object_id AND c.column_id=fc.parent_column_id WHERE f.parent_object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND c.name=N'BranchId'; IF @CloudEquipmentBranchFk IS NOT NULL EXEC(N'ALTER TABLE PrintCraftBackup.Equipment DROP CONSTRAINT '+QUOTENAME(@CloudEquipmentBranchFk)); END;",
            "IF OBJECT_ID(N'PrintCraftBackup.Equipment',N'U') IS NULL CREATE TABLE PrintCraftBackup.Equipment (EquipmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudEquipment PRIMARY KEY,BranchId INT NULL,MachineName NVARCHAR(100) NOT NULL,MachineType NVARCHAR(60) NULL,Status NVARCHAR(30) NOT NULL CONSTRAINT DF_CloudEquipment_Status DEFAULT N'Operational',DowntimeReason NVARCHAR(250) NULL,UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudEquipment_UpdatedAt DEFAULT GETDATE(),CONSTRAINT FK_CloudEquipment_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId)); IF COL_LENGTH(N'PrintCraftBackup.Equipment',N'BranchId') IS NULL ALTER TABLE PrintCraftBackup.Equipment ADD BranchId INT NULL; IF COL_LENGTH(N'PrintCraftBackup.Equipment',N'MachineType') IS NULL ALTER TABLE PrintCraftBackup.Equipment ADD MachineType NVARCHAR(60) NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND name=N'BranchId' AND is_nullable=0) AND EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Equipment_Branch_Machine' AND object_id=OBJECT_ID(N'PrintCraftBackup.Equipment')) DROP INDEX UX_Equipment_Branch_Machine ON PrintCraftBackup.Equipment; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND name=N'BranchId' AND is_nullable=0) ALTER TABLE PrintCraftBackup.Equipment ALTER COLUMN BranchId INT NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND name=N'MachineType' AND is_nullable=0) ALTER TABLE PrintCraftBackup.Equipment ALTER COLUMN MachineType NVARCHAR(60) NULL; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Equipment_Branch_Machine' AND object_id=OBJECT_ID(N'PrintCraftBackup.Equipment')) CREATE UNIQUE INDEX UX_Equipment_Branch_Machine ON PrintCraftBackup.Equipment(BranchId,MachineName);",
            "IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_CloudEquipment_Branches' AND parent_object_id=OBJECT_ID(N'PrintCraftBackup.Equipment')) ALTER TABLE PrintCraftBackup.Equipment ADD CONSTRAINT FK_CloudEquipment_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId);",
            "DECLARE @EquipmentUpdatedAtDefault sysname; SELECT TOP (1) @EquipmentUpdatedAtDefault=name FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.Equipment'),N'UpdatedAt',N'ColumnId'); IF @EquipmentUpdatedAtDefault IS NOT NULL AND @EquipmentUpdatedAtDefault<>N'DF_CloudEquipment_UpdatedAt' AND @EquipmentUpdatedAtDefault<>N'DF_Equipment_UpdatedAt_MigrationDefault' EXEC(N'ALTER TABLE PrintCraftBackup.Equipment DROP CONSTRAINT '+QUOTENAME(@EquipmentUpdatedAtDefault)); UPDATE PrintCraftBackup.Equipment SET UpdatedAt=GETDATE() WHERE UpdatedAt IS NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND name=N'UpdatedAt' AND is_nullable=1) ALTER TABLE PrintCraftBackup.Equipment ALTER COLUMN UpdatedAt DATETIME2 NOT NULL; IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.Equipment'),N'UpdatedAt',N'ColumnId')) ALTER TABLE PrintCraftBackup.Equipment ADD CONSTRAINT DF_Equipment_UpdatedAt_MigrationDefault DEFAULT GETDATE() FOR UpdatedAt;",
            "DECLARE @CloudEquipmentStatusDefault sysname; SELECT TOP (1) @CloudEquipmentStatusDefault=name FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.Equipment'),N'Status',N'ColumnId'); IF @CloudEquipmentStatusDefault IS NOT NULL AND @CloudEquipmentStatusDefault<>N'DF_CloudEquipment_Status' AND @CloudEquipmentStatusDefault<>N'DF_CloudEquipment_Status_Migration' EXEC(N'ALTER TABLE PrintCraftBackup.Equipment DROP CONSTRAINT '+QUOTENAME(@CloudEquipmentStatusDefault)); IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID(N'PrintCraftBackup.Equipment') AND parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'PrintCraftBackup.Equipment'),N'Status',N'ColumnId')) ALTER TABLE PrintCraftBackup.Equipment ADD CONSTRAINT DF_CloudEquipment_Status_Migration DEFAULT N'Operational' FOR Status;",
            "IF OBJECT_ID(N'PrintCraftBackup.VoidRefundRequests',N'U') IS NULL CREATE TABLE PrintCraftBackup.VoidRefundRequests (RequestId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudVoidRefundRequests PRIMARY KEY,BranchId INT NOT NULL,TicketNumber NVARCHAR(40) NOT NULL,InvoiceCode NVARCHAR(40) NOT NULL,Amount DECIMAL(12,2) NOT NULL,RequestType NVARCHAR(20) NOT NULL,Reason NVARCHAR(250) NOT NULL,RequestedBy NVARCHAR(80) NOT NULL,Status NVARCHAR(20) NOT NULL,OverrideNote NVARCHAR(250) NULL,ApprovedBy NVARCHAR(80) NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudVoidRefundRequests_CreatedAt DEFAULT GETDATE(),CONSTRAINT FK_CloudVoidRefundRequests_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId));",
            "IF OBJECT_ID(N'PrintCraftBackup.ServiceCatalog',N'U') IS NULL CREATE TABLE PrintCraftBackup.ServiceCatalog (ServiceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudServiceCatalog PRIMARY KEY,ServiceName NVARCHAR(100) NOT NULL,Category NVARCHAR(60) NOT NULL,UnitType NVARCHAR(30) NOT NULL,BasePrice DECIMAL(12,2) NOT NULL,MaterialCost DECIMAL(12,2) NOT NULL,IsActive BIT NOT NULL CONSTRAINT DF_CloudServiceCatalog_IsActive DEFAULT (1));",
            "IF OBJECT_ID(N'PrintCraftBackup.ClientTiers',N'U') IS NULL CREATE TABLE PrintCraftBackup.ClientTiers (TierId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudClientTiers PRIMARY KEY,TierName NVARCHAR(60) NOT NULL,TierCode NVARCHAR(20) NULL,MinAnnualSpend DECIMAL(12,2) NOT NULL,CreditTerms NVARCHAR(30) NOT NULL,CreditLimit DECIMAL(12,2) NOT NULL);",
            "IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers',N'U') IS NULL CREATE TABLE PrintCraftBackup.LoyaltyTiers (LoyaltyTierId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudLoyaltyTiers PRIMARY KEY,TierCode NVARCHAR(20) NOT NULL,DiscountPercent DECIMAL(5,2) NOT NULL,RequiredPoints INT NOT NULL,PointsEarnPer100 INT NOT NULL,RetentionReason NVARCHAR(500) NULL,IsActive BIT NOT NULL CONSTRAINT DF_CloudLoyaltyTiers_IsActive DEFAULT (1)); IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_LoyaltyTiers_TierCode' AND object_id=OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers')) CREATE UNIQUE INDEX UX_LoyaltyTiers_TierCode ON PrintCraftBackup.LoyaltyTiers(TierCode);",
            "IF OBJECT_ID(N'PrintCraftBackup.BiRetentionActions',N'U') IS NULL CREATE TABLE PrintCraftBackup.BiRetentionActions (ActionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudBiRetentionActions PRIMARY KEY,BranchId INT NULL,ActionType NVARCHAR(80) NOT NULL,TargetClientName NVARCHAR(120) NOT NULL,BiMetricTrigger NVARCHAR(120) NOT NULL,DocumentedReason NVARCHAR(500) NOT NULL,ExecutedBy NVARCHAR(80) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudBiRetentionActions_CreatedAt DEFAULT GETDATE(),CONSTRAINT FK_CloudBiRetentionActions_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId));",
            "IF OBJECT_ID(N'PrintCraftBackup.Subscriptions',N'U') IS NULL CREATE TABLE PrintCraftBackup.Subscriptions (SubscriptionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudSubscriptions PRIMARY KEY,BranchId INT NOT NULL,PlanTier NVARCHAR(40) NOT NULL,MonthlyFee DECIMAL(12,2) NOT NULL,BillingStatus NVARCHAR(20) NOT NULL,RenewalDate DATETIME2 NOT NULL,CONSTRAINT FK_CloudSubscriptions_Branches FOREIGN KEY (BranchId) REFERENCES PrintCraftBackup.Branches(BranchId));",
            "IF OBJECT_ID(N'PrintCraftBackup.PlatformPolicies',N'U') IS NULL CREATE TABLE PrintCraftBackup.PlatformPolicies (PolicyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudPlatformPolicies PRIMARY KEY,PolicyType NVARCHAR(60) NOT NULL,Version NVARCHAR(20) NOT NULL,Content NVARCHAR(MAX) NOT NULL,ContentFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudPlatformPolicies_ContentFormat DEFAULT N'Text',Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudPlatformPolicies_Status DEFAULT N'Published',UpdatedBy NVARCHAR(80) NOT NULL,UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudPlatformPolicies_UpdatedAt DEFAULT GETDATE()); IF COL_LENGTH(N'PrintCraftBackup.PlatformPolicies',N'ContentFormat') IS NULL ALTER TABLE PrintCraftBackup.PlatformPolicies ADD ContentFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudPlatformPolicies_ContentFormat_Migration DEFAULT N'Text' WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.PlatformPolicies',N'Status') IS NULL ALTER TABLE PrintCraftBackup.PlatformPolicies ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudPlatformPolicies_Status_Migration DEFAULT N'Published' WITH VALUES;",
            "IF OBJECT_ID(N'PrintCraftBackup.AuditLogs',N'U') IS NULL CREATE TABLE PrintCraftBackup.AuditLogs (LogId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudAuditLogs PRIMARY KEY,UserRole NVARCHAR(30) NOT NULL,Username NVARCHAR(80) NOT NULL,Module NVARCHAR(60) NOT NULL,Action NVARCHAR(80) NOT NULL,Details NVARCHAR(500) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudAuditLogs_CreatedAt DEFAULT GETDATE(),UserId INT NULL,BranchId INT NULL,Outcome NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudAuditLogs_Outcome DEFAULT N'Recorded'); IF COL_LENGTH(N'PrintCraftBackup.AuditLogs',N'Outcome') IS NULL ALTER TABLE PrintCraftBackup.AuditLogs ADD Outcome NVARCHAR(20) NOT NULL CONSTRAINT DF_CloudAuditLogs_Outcome_Migration DEFAULT N'Recorded' WITH VALUES;",
            "IF COL_LENGTH(N'PrintCraftBackup.Clients',N'LifetimeSpend') IS NULL ALTER TABLE PrintCraftBackup.Clients ADD LifetimeSpend DECIMAL(18,2) NOT NULL CONSTRAINT DF_CloudClients_LifetimeSpend DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.Clients',N'TierId') IS NULL ALTER TABLE PrintCraftBackup.Clients ADD TierId INT NULL;",
            "IF COL_LENGTH(N'PrintCraftBackup.PaymentTransactions',N'LoyaltyRewardId') IS NULL ALTER TABLE PrintCraftBackup.PaymentTransactions ADD LoyaltyRewardId INT NULL; IF COL_LENGTH(N'PrintCraftBackup.PaymentTransactions',N'DiscountSource') IS NULL ALTER TABLE PrintCraftBackup.PaymentTransactions ADD DiscountSource NVARCHAR(20) NULL; IF COL_LENGTH(N'PrintCraftBackup.PaymentTransactions',N'TierMultiplier') IS NULL ALTER TABLE PrintCraftBackup.PaymentTransactions ADD TierMultiplier DECIMAL(6,2) NOT NULL CONSTRAINT DF_CloudPaymentTransactions_TierMultiplier DEFAULT (1) WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.PaymentTransactions',N'PromoUsageCounted') IS NULL ALTER TABLE PrintCraftBackup.PaymentTransactions ADD PromoUsageCounted BIT NOT NULL CONSTRAINT DF_CloudPaymentTransactions_PromoUsageCounted DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.PaymentTransactions',N'LoyaltyRewardRedeemed') IS NULL ALTER TABLE PrintCraftBackup.PaymentTransactions ADD LoyaltyRewardRedeemed BIT NOT NULL CONSTRAINT DF_CloudPaymentTransactions_LoyaltyRewardRedeemed DEFAULT (0) WITH VALUES;",
            "IF COL_LENGTH(N'PrintCraftBackup.AuditLogs',N'UserId') IS NULL ALTER TABLE PrintCraftBackup.AuditLogs ADD UserId INT NULL; IF COL_LENGTH(N'PrintCraftBackup.AuditLogs',N'BranchId') IS NULL ALTER TABLE PrintCraftBackup.AuditLogs ADD BranchId INT NULL;",
            "IF OBJECT_ID(N'PrintCraftBackup.Branches',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Branches',N'BranchEmail') IS NULL ALTER TABLE PrintCraftBackup.Branches ADD BranchEmail NVARCHAR(150) NULL; IF OBJECT_ID(N'PrintCraftBackup.Branches',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Branches',N'OperatingHours') IS NULL ALTER TABLE PrintCraftBackup.Branches ADD OperatingHours NVARCHAR(120) NOT NULL CONSTRAINT DF_CloudBranches_OperatingHours DEFAULT N'Mon-Sat, 8:00 AM - 7:00 PM' WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.Branches',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Branches',N'City') IS NULL ALTER TABLE PrintCraftBackup.Branches ADD City NVARCHAR(100) NOT NULL CONSTRAINT DF_CloudBranches_City DEFAULT N'Unspecified' WITH VALUES;",
            "IF OBJECT_ID(N'PrintCraftBackup.ClientTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.ClientTiers',N'TierCode') IS NULL ALTER TABLE PrintCraftBackup.ClientTiers ADD TierCode NVARCHAR(20) NULL; IF OBJECT_ID(N'PrintCraftBackup.ClientTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.ClientTiers',N'DiscountRate') IS NULL ALTER TABLE PrintCraftBackup.ClientTiers ADD DiscountRate DECIMAL(5,2) NOT NULL CONSTRAINT DF_CloudClientTiers_DiscountRate DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.ClientTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.ClientTiers',N'PointsMultiplier') IS NULL ALTER TABLE PrintCraftBackup.ClientTiers ADD PointsMultiplier DECIMAL(6,2) NOT NULL CONSTRAINT DF_CloudClientTiers_PointsMultiplier DEFAULT (1) WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.ClientTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.ClientTiers',N'EligibleServices') IS NULL ALTER TABLE PrintCraftBackup.ClientTiers ADD EligibleServices NVARCHAR(250) NOT NULL CONSTRAINT DF_CloudClientTiers_EligibleServices DEFAULT N'All services' WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.ClientTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.ClientTiers',N'IsActive') IS NULL ALTER TABLE PrintCraftBackup.ClientTiers ADD IsActive BIT NOT NULL CONSTRAINT DF_CloudClientTiers_IsActive DEFAULT (1) WITH VALUES;",
            "IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.LoyaltyTiers',N'MinimumOrder') IS NULL ALTER TABLE PrintCraftBackup.LoyaltyTiers ADD MinimumOrder DECIMAL(12,2) NOT NULL CONSTRAINT DF_CloudLoyaltyTiers_MinimumOrder DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.LoyaltyTiers',N'ValidityDays') IS NULL ALTER TABLE PrintCraftBackup.LoyaltyTiers ADD ValidityDays INT NOT NULL CONSTRAINT DF_CloudLoyaltyTiers_ValidityDays DEFAULT (90) WITH VALUES;",
            "IF OBJECT_ID(N'PrintCraftBackup.Promos',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Promos',N'StartDate') IS NULL ALTER TABLE PrintCraftBackup.Promos ADD StartDate DATETIME2 NULL; IF OBJECT_ID(N'PrintCraftBackup.Promos',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Promos',N'UsageLimit') IS NULL ALTER TABLE PrintCraftBackup.Promos ADD UsageLimit INT NULL; IF OBJECT_ID(N'PrintCraftBackup.Promos',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Promos',N'UsedCount') IS NULL ALTER TABLE PrintCraftBackup.Promos ADD UsedCount INT NOT NULL CONSTRAINT DF_CloudPromos_UsedCount DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.Promos',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Promos',N'MinimumSpend') IS NULL ALTER TABLE PrintCraftBackup.Promos ADD MinimumSpend DECIMAL(12,2) NOT NULL CONSTRAINT DF_CloudPromos_MinimumSpend DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.Promos',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Promos',N'EligibleBranchId') IS NULL ALTER TABLE PrintCraftBackup.Promos ADD EligibleBranchId INT NULL;",
            "IF OBJECT_ID(N'PrintCraftBackup.Enquiries',N'U') IS NULL CREATE TABLE PrintCraftBackup.Enquiries (EnquiryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudEnquiries PRIMARY KEY,EnquiryCode NVARCHAR(50) NOT NULL,ClientId INT NOT NULL,ProductCategory NVARCHAR(80) NOT NULL,Specifications NVARCHAR(1000) NOT NULL,EstimatedCost DECIMAL(18,2) NOT NULL,Status NVARCHAR(30) NOT NULL,FollowUpDate DATETIME2 NULL,CreatedAt DATETIME2 NOT NULL,IsArchived BIT NOT NULL CONSTRAINT DF_CloudEnquiries_IsArchived DEFAULT (0),BranchId INT NULL,CONSTRAINT FK_CloudEnquiries_Clients FOREIGN KEY(ClientId) REFERENCES PrintCraftBackup.Clients(ClientId)); IF COL_LENGTH(N'PrintCraftBackup.Enquiries',N'IsArchived') IS NULL ALTER TABLE PrintCraftBackup.Enquiries ADD IsArchived BIT NOT NULL CONSTRAINT DF_CloudEnquiries_IsArchived_Migration DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'PrintCraftBackup.Enquiries',N'BranchId') IS NULL ALTER TABLE PrintCraftBackup.Enquiries ADD BranchId INT NULL; IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Enquiries_EnquiryCode' AND object_id=OBJECT_ID(N'PrintCraftBackup.Enquiries')) CREATE UNIQUE INDEX UX_Enquiries_EnquiryCode ON PrintCraftBackup.Enquiries(EnquiryCode);",
            "UPDATE PrintCraftBackup.Enquiries SET BranchId=COALESCE((SELECT TOP (1) o.BranchId FROM PrintCraftBackup.PrintOrders o WHERE o.PrintOrderId=EnquiryId),(SELECT TOP (1) BranchId FROM dbo.Branches WHERE BranchCode=N'MAIN')) FROM PrintCraftBackup.Enquiries f WHERE f.BranchId IS NULL;",
            "IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_PrintCraftBackup_Enquiries_Branches') ALTER TABLE PrintCraftBackup.Enquiries ADD CONSTRAINT FK_PrintCraftBackup_Enquiries_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId);",
            "IF OBJECT_ID(N'PrintCraftBackup.Payments',N'U') IS NULL CREATE TABLE PrintCraftBackup.Payments(PaymentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudPayments PRIMARY KEY,PaymentTransactionId INT NOT NULL,PrintOrderId INT NOT NULL,BranchId INT NOT NULL,Amount DECIMAL(18,2) NOT NULL,Method NVARCHAR(30) NOT NULL,ReferenceNo NVARCHAR(50) NULL,CreatedBy NVARCHAR(80) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudPayments_CreatedAt DEFAULT SYSUTCDATETIME());",
            "IF OBJECT_ID(N'PrintCraftBackup.MaterialMovements',N'U') IS NULL CREATE TABLE PrintCraftBackup.MaterialMovements(MaterialMovementId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudMaterialMovements PRIMARY KEY,MaterialId INT NOT NULL,BranchId INT NOT NULL,BatchId INT NULL,MovementType NVARCHAR(40) NOT NULL,Quantity DECIMAL(18,3) NOT NULL,ReferenceCode NVARCHAR(100) NULL,Notes NVARCHAR(500) NULL,CreatedBy NVARCHAR(80) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudMaterialMovements_CreatedAt DEFAULT SYSUTCDATETIME()); IF COL_LENGTH(N'PrintCraftBackup.MaterialMovements',N'BatchId') IS NULL ALTER TABLE PrintCraftBackup.MaterialMovements ADD BatchId INT NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.MaterialMovements') AND name=N'ReferenceCode' AND max_length<200) ALTER TABLE PrintCraftBackup.MaterialMovements ALTER COLUMN ReferenceCode NVARCHAR(100) NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.MaterialMovements') AND name=N'Notes' AND max_length<1000) ALTER TABLE PrintCraftBackup.MaterialMovements ALTER COLUMN Notes NVARCHAR(500) NULL;",
            "IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTransactions',N'U') IS NULL CREATE TABLE PrintCraftBackup.LoyaltyTransactions(LoyaltyTransactionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CloudLoyaltyTransactions PRIMARY KEY,ClientId INT NOT NULL,PrintOrderId INT NULL,PaymentTransactionId INT NULL,Points INT NOT NULL,TransactionType NVARCHAR(30) NOT NULL,Details NVARCHAR(500) NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CloudLoyaltyTransactions_CreatedAt DEFAULT SYSUTCDATETIME());",
            "IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.LoyaltyTiers',N'StartDate') IS NULL ALTER TABLE PrintCraftBackup.LoyaltyTiers ADD StartDate DATETIME2 NOT NULL CONSTRAINT DF_CloudLoyaltyTiers_StartDate DEFAULT SYSUTCDATETIME() WITH VALUES; IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.LoyaltyTiers',N'ExpiryDate') IS NULL ALTER TABLE PrintCraftBackup.LoyaltyTiers ADD ExpiryDate DATETIME2 NULL; IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTiers',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.LoyaltyTiers',N'RetentionReason') IS NULL ALTER TABLE PrintCraftBackup.LoyaltyTiers ADD RetentionReason NVARCHAR(500) NULL; IF OBJECT_ID(N'PrintCraftBackup.LoyaltyTransactions',N'U') IS NOT NULL AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'PrintCraftBackup.LoyaltyTransactions') AND name=N'Details' AND max_length<1000) ALTER TABLE PrintCraftBackup.LoyaltyTransactions ALTER COLUMN Details NVARCHAR(500) NULL; IF OBJECT_ID(N'PrintCraftBackup.Branches',N'U') IS NOT NULL AND COL_LENGTH(N'PrintCraftBackup.Branches',N'ContactNumber') IS NULL ALTER TABLE PrintCraftBackup.Branches ADD ContactNumber NVARCHAR(30) NULL;"
        };

        private sealed class TableSpec
        {
            public readonly string Name;
            public readonly string Key;
            public TableSpec(string name, string key) { Name = name; Key = key; }
        }

        private sealed class CloudSettings
        {
            public readonly string MasterConnectionString;
            public readonly string TenantConnectionString;
            public CloudSettings(string masterConnectionString, string tenantConnectionString) { MasterConnectionString = masterConnectionString; TenantConnectionString = tenantConnectionString; }
        }

        private sealed class CloudBackupSetupForm : Form
        {
            private readonly TextBox masterDatabase;
            private readonly TextBox masterPassword;
            private readonly TextBox tenantDatabase;
            private readonly TextBox tenantPassword;

            public CloudBackupSetupForm()
            {
                Text = "Configure PrintCraft Cloud Backup";
                StartPosition = FormStartPosition.CenterScreen;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = true;
                AutoScaleMode = AutoScaleMode.Dpi;
                ClientSize = new Size(560, 420);
                BackColor = Color.FromArgb(248, 250, 252);
                Font = new Font("Segoe UI", 9F);

                Controls.Add(new Label { Text = "Connect local databases to their cloud backup targets", Location = new Point(24, 18), Size = new Size(510, 28), Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 138) });
                Controls.Add(new Label { Text = "Passwords are stored encrypted for this Windows user. They are never written to the project files.", Location = new Point(24, 50), Size = new Size(510, 38), ForeColor = Color.FromArgb(71, 85, 105) });

                Controls.Add(new Label { Text = "MASTER BACKUP · " + MasterServer + " · login " + MasterLogin, Location = new Point(24, 100), Size = new Size(510, 22), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
                masterDatabase = AddInput("Cloud database name", MasterLogin, 128);
                masterPassword = AddInput("Password", string.Empty, 177);
                masterPassword.UseSystemPasswordChar = true;

                Controls.Add(new Label { Text = "TENANT A BACKUP · " + TenantServer + " · login " + TenantLogin, Location = new Point(24, 230), Size = new Size(510, 22), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
                tenantDatabase = AddInput("Cloud database name", TenantLogin, 258);
                tenantPassword = AddInput("Password", string.Empty, 307);
                tenantPassword.UseSystemPasswordChar = true;

                var skip = new Button { Text = "Use Local Only", Location = new Point(24, 360), Size = new Size(130, 36), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Color.White };
                var save = new Button { Text = "Verify & Save", Location = new Point(390, 360), Size = new Size(144, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 58, 138), ForeColor = Color.White };
                save.FlatAppearance.BorderSize = 0;
                save.Click += Save_Click;
                Controls.Add(skip);
                Controls.Add(save);
                CancelButton = skip;
                AcceptButton = save;
            }

            private TextBox AddInput(string labelText, string initialText, int top)
            {
                var label = new Label { Text = labelText, Location = new Point(24, top), Size = new Size(170, 20), ForeColor = Color.FromArgb(51, 65, 85) };
                var input = new TextBox { Text = initialText, Location = new Point(202, top - 2), Size = new Size(330, 25), Font = new Font("Segoe UI", 9.5F) };
                Controls.Add(label);
                Controls.Add(input);
                return input;
            }

            private void Save_Click(object sender, EventArgs e)
            {
                try
                {
                    var masterConnectionString = BuildConnectionString(MasterServer, MasterLogin, masterDatabase.Text, masterPassword.Text);
                    var tenantConnectionString = BuildConnectionString(TenantServer, TenantLogin, tenantDatabase.Text, tenantPassword.Text);
                    using (var master = new SqlConnection(masterConnectionString)) master.Open();
                    using (var tenant = new SqlConnection(tenantConnectionString)) tenant.Open();
                    SaveSettings(masterConnectionString, tenantConnectionString);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception exception)
                {
                    MessageBox.Show(this, "The cloud connections could not be verified and saved. Check the database names, network access, and credentials.\r\n\r\n" + exception.Message, "Cloud connection failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
