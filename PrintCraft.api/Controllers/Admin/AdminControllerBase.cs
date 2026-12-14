using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.infrastructure.data;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

public abstract class AdminControllerBase : ControllerBase
{
    private readonly string masterConnectionString;

    protected AdminControllerBase(IConfiguration configuration)
    {
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    protected async Task<AdminContext> OpenAdminContextAsync(int adminUserId, CancellationToken cancellationToken)
    {
        if (adminUserId <= 0) throw new AdminForbiddenException("An active Admin account is required.");
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var companyHeader = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(companyHeader) && (!int.TryParse(companyHeader, NumberStyles.None, CultureInfo.InvariantCulture, out companyId) || companyId <= 0))
            throw new ArgumentException("X-Company-Id must contain a positive company ID.");

        var connection = new SqlConnection(DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId));
        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT Username FROM dbo.Users WHERE UserId=@Id AND Role=N'Admin' AND IsActive=1 AND EXISTS(SELECT 1 FROM dbo.Subscriptions WHERE BillingStatus=N'Active' AND RenewalDate>=CONVERT(date,GETDATE()))", connection);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = adminUserId;
            var username = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(username)) throw new AdminForbiddenException("An active Admin account is required.");
            return new AdminContext(connection, adminUserId, username, companyId);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    protected IActionResult ServiceError(Exception exception, string title)
    {
        if (exception is AdminForbiddenException) return StatusCode(StatusCodes.Status403Forbidden, new { error = exception.Message });
        if (exception is ArgumentException or InvalidOperationException) return BadRequest(new { error = exception.Message });
        return Problem(statusCode: StatusCodes.Status500InternalServerError, title: title, detail: exception.Message);
    }

    protected static async Task<List<Dictionary<string, object?>>> QueryAsync(SqlConnection connection, string sql, CancellationToken cancellationToken, SqlTransaction? transaction = null, params (string Name, object? Value)[] parameters)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
        var rows = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < reader.FieldCount; index++) row[reader.GetName(index)] = reader.IsDBNull(index) ? null : reader.GetValue(index);
            rows.Add(row);
        }
        return rows;
    }

    protected static async Task<int> ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql, CancellationToken cancellationToken, params (string Name, object? Value)[] parameters)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    protected static async Task AuditAsync(SqlConnection connection, SqlTransaction? transaction, AdminContext actor, string module, string action, CancellationToken cancellationToken, string? details = null)
    {
        await AuditLogger.LogAsync(connection, transaction, actor.UserId, null, "Admin", actor.Username, module, action, details ?? module + " " + action, cancellationToken);
    }

    protected static string Text(AdminModuleSaveRequest request, string key) => request.Fields.TryGetValue(key, out var value) && value.ValueKind != JsonValueKind.Null ? value.ToString().Trim() : string.Empty;
    protected static int Integer(AdminModuleSaveRequest request, string key) => int.TryParse(Text(request, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
    protected static int? NullableInteger(AdminModuleSaveRequest request, string key) => int.TryParse(Text(request, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0 ? value : null;
    protected static decimal Number(AdminModuleSaveRequest request, string key) => decimal.TryParse(Text(request, key), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0m;
    protected static bool Bool(AdminModuleSaveRequest request, string key) => bool.TryParse(Text(request, key), out var value) && value;
    protected static DateTime Date(AdminModuleSaveRequest request, string key) => DateTime.TryParse(Text(request, key), CultureInfo.InvariantCulture, DateTimeStyles.None, out var value) ? value.Date : DateTime.Today;

    protected sealed class AdminContext : IAsyncDisposable
    {
        public SqlConnection Connection { get; }
        public int UserId { get; }
        public string Username { get; }
        public int CompanyId { get; }

        public AdminContext(SqlConnection connection, int userId, string username, int companyId)
        {
            Connection = connection;
            UserId = userId;
            Username = username;
            CompanyId = companyId;
        }

        public ValueTask DisposeAsync() => Connection.DisposeAsync();
    }

    protected sealed class AdminForbiddenException : Exception
    {
        public AdminForbiddenException(string message) : base(message) { }
    }
}

public sealed class AdminModuleSaveRequest
{
    public int AdminUserId { get; set; }
    public int Id { get; set; }
    public string Tab { get; set; } = string.Empty;
    public Dictionary<string, JsonElement> Fields { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
