using System.Data;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Services;

public static class AuditLogger
{
    public static SqlCommand CreateCommand(SqlConnection connection, SqlTransaction? transaction, int? userId, int? branchId, string role, string username, string module, string action, string details, string outcome = "Success")
    {
        var command = new SqlCommand(@"INSERT dbo.AuditLogs(UserId,BranchId,UserRole,Username,Module,Action,Details,CreatedAt,Outcome)
VALUES(@UserId,@BranchId,@Role,@Username,@Module,@Action,LEFT(@Details,500),SYSUTCDATETIME(),@Outcome);", connection, transaction);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = (object?)userId ?? DBNull.Value;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = (object?)branchId ?? DBNull.Value;
        command.Parameters.Add("@Role", SqlDbType.NVarChar, 30).Value = role;
        command.Parameters.Add("@Username", SqlDbType.NVarChar, 80).Value = username;
        command.Parameters.Add("@Module", SqlDbType.NVarChar, 60).Value = module;
        command.Parameters.Add("@Action", SqlDbType.NVarChar, 80).Value = action;
        command.Parameters.Add("@Details", SqlDbType.NVarChar, 500).Value = details ?? string.Empty;
        command.Parameters.Add("@Outcome", SqlDbType.NVarChar, 20).Value = outcome;
        return command;
    }

    public static async Task LogAsync(SqlConnection connection, SqlTransaction? transaction, int? userId, int? branchId, string role, string username, string module, string action, string details, CancellationToken cancellationToken, string outcome = "Success")
    {
        await using var command = CreateCommand(connection, transaction, userId, branchId, role, username, module, action, details, outcome);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static void Log(SqlConnection connection, SqlTransaction? transaction, int? userId, int? branchId, string role, string username, string module, string action, string details, string outcome = "Success")
    {
        using var command = CreateCommand(connection, transaction, userId, branchId, role, username, module, action, details, outcome);
        command.ExecuteNonQuery();
    }
}