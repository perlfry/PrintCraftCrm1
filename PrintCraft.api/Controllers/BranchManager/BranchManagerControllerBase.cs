using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.infrastructure.data;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.BranchManager;

public abstract class BranchManagerControllerBase : ControllerBase
{
    private readonly string masterConnectionString;

    protected BranchManagerControllerBase(IConfiguration configuration)
    {
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    protected async Task<BranchManagerContext> OpenManagerContextAsync(CancellationToken cancellationToken)
    {
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var companyHeader = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(companyHeader) && (!int.TryParse(companyHeader, out companyId) || companyId <= 0))
            throw new InvalidOperationException("X-Company-Id must be a positive integer.");
        if (!int.TryParse(Request.Headers["X-Staff-User-Id"].FirstOrDefault(), out var staffUserId) || staffUserId <= 0)
            throw new BranchManagerForbiddenException("An active Branch Manager account is required.");
        var tenant = DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId);
        var connection = new SqlConnection(tenant);
        await connection.OpenAsync(cancellationToken);
        const string sql = @"SELECT TOP (1) s.StaffUserId,s.Username,u.BranchId,b.BranchName,s.RoleName,u.Role
FROM dbo.StaffUsers AS s INNER JOIN dbo.Users AS u ON u.Username=s.Username
INNER JOIN dbo.Branches AS b ON b.BranchId=u.BranchId
WHERE s.StaffUserId=@StaffUserId AND s.IsActive=1 AND u.IsActive=1 AND b.Status=N'Active'
AND EXISTS(SELECT 1 FROM dbo.Subscriptions sub WHERE sub.BranchId=u.BranchId AND sub.BillingStatus=N'Active' AND sub.RenewalDate>=CONVERT(date,GETDATE()))
AND s.RoleName IN (N'Manager',N'BranchManager',N'Branch Manager') AND u.Role IN (N'Manager',N'BranchManager',N'Branch Manager');";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StaffUserId", SqlDbType.Int).Value = staffUserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            await connection.DisposeAsync();
            throw new BranchManagerForbiddenException("This manager account is not assigned to an active branch.");
        }
        var context = new BranchManagerContext(connection, reader.GetInt32(2), Text(reader, 3), Text(reader, 1), reader.GetInt32(0));
        await reader.DisposeAsync();
        return context;
    }

    protected IActionResult ServiceError(Exception exception, string title)
    {
        if (exception is BranchManagerForbiddenException) return StatusCode(StatusCodes.Status403Forbidden, new { error = exception.Message });
        return Problem(statusCode: StatusCodes.Status500InternalServerError, title: title, detail: exception.Message);
    }

    protected static async Task<List<T>> ReadListAsync<T>(SqlCommand command, Func<SqlDataReader, T> map, CancellationToken cancellationToken)
    {
        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) rows.Add(map(reader));
        return rows;
    }

    protected static string Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;
    protected static decimal Decimal(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0m : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    protected static int Integer(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    protected static DateTime? NullableDate(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    protected static SqlParameter Add(SqlCommand command, string name, SqlDbType type, object? value, int size = 0)
    {
        var parameter = size == 0 ? command.Parameters.Add(name, type) : command.Parameters.Add(name, type, size);
        parameter.Value = value ?? DBNull.Value;
        return parameter;
    }
    protected static void AddCommonAudit(SqlConnection connection, SqlTransaction? transaction, BranchManagerContext manager, string module, string action, string details)
    {
        AuditLogger.Log(connection, transaction, null, manager.BranchId, "Branch Manager", manager.Username, module, action, details);
    }

    protected sealed class BranchManagerContext : IAsyncDisposable
    {
        public SqlConnection Connection { get; }
        public int BranchId { get; }
        public string BranchName { get; }
        public string Username { get; }
        public int StaffUserId { get; }
        public BranchManagerContext(SqlConnection connection, int branchId, string branchName, string username, int staffUserId)
        {
            Connection = connection; BranchId = branchId; BranchName = branchName; Username = username; StaffUserId = staffUserId;
        }
        public ValueTask DisposeAsync() => Connection.DisposeAsync();
    }

    protected sealed class BranchManagerForbiddenException : Exception
    {
        public BranchManagerForbiddenException(string message) : base(message) { }
    }
}
