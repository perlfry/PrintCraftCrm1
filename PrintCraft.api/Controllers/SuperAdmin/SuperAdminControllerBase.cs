using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.infrastructure.data;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.SuperAdmin;

public abstract class SuperAdminControllerBase : ControllerBase
{
    private readonly string masterConnectionString;

    protected SuperAdminControllerBase(IConfiguration configuration)
    {
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    protected async Task<SuperAdminContext> OpenSuperAdminContextAsync(CancellationToken cancellationToken)
    {
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var companyHeader = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(companyHeader) && (!int.TryParse(companyHeader, NumberStyles.None, CultureInfo.InvariantCulture, out companyId) || companyId <= 0))
            throw new SuperAdminForbiddenException("X-Company-Id must be a positive integer.");
        if (!int.TryParse(Request.Headers["X-Staff-User-Id"].FirstOrDefault(), NumberStyles.None, CultureInfo.InvariantCulture, out var staffUserId) || staffUserId <= 0)
            throw new SuperAdminForbiddenException("An active Super Admin account is required.");

        var tenant = DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId);
        var connection = new SqlConnection(tenant);
        await connection.OpenAsync(cancellationToken);
        const string sql = @"SELECT TOP (1) s.StaffUserId,s.Username,u.UserId,u.FullName
FROM dbo.StaffUsers AS s INNER JOIN dbo.Users AS u ON u.Username=s.Username
WHERE s.StaffUserId=@StaffUserId AND s.IsActive=1 AND u.IsActive=1
AND s.RoleName IN(N'Super Admin',N'SuperAdmin') AND u.Role IN(N'Super Admin',N'SuperAdmin');";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StaffUserId", SqlDbType.Int).Value = staffUserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            await connection.DisposeAsync();
            throw new SuperAdminForbiddenException("This account is not an active Super Admin.");
        }
        var context = new SuperAdminContext(connection, reader.GetInt32(2), Text(reader, 1), Integer(reader, 0), companyId);
        await reader.DisposeAsync();
        return context;
    }

    protected IActionResult ServiceError(Exception exception, string title)
    {
        if (exception is SuperAdminForbiddenException) return StatusCode(StatusCodes.Status403Forbidden, new { error = exception.Message });
        if (exception is ArgumentException or InvalidOperationException)
            return BadRequest(new { title, detail = exception.Message });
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

    protected static async Task AddAuditAsync(SqlConnection connection, SqlTransaction? transaction, SuperAdminContext actor, string module, string action, string details, CancellationToken cancellationToken, string outcome = "Success")
    {
        await AuditLogger.LogAsync(connection, transaction, actor.UserId, null, "Super Admin", actor.Username, module, action, details, cancellationToken, outcome);
    }

    protected sealed class SuperAdminContext : IAsyncDisposable
    {
        public SqlConnection Connection { get; }
        public int UserId { get; }
        public string Username { get; }
        public int StaffUserId { get; }
        public int CompanyId { get; }

        public SuperAdminContext(SqlConnection connection, int userId, string username, int staffUserId, int companyId)
        {
            Connection = connection;
            UserId = userId;
            Username = username;
            StaffUserId = staffUserId;
            CompanyId = companyId;
        }

        public ValueTask DisposeAsync() => Connection.DisposeAsync();
    }

    protected sealed class SuperAdminForbiddenException : Exception
    {
        public SuperAdminForbiddenException(string message) : base(message) { }
    }
}
