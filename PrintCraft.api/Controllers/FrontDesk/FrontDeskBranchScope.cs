using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.FrontDesk;

internal static class FrontDeskBranchScope
{
    public static async Task<FrontDeskBranchActor?> FromHeaderAsync(HttpRequest request, SqlConnection connection, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        if (!int.TryParse(request.Headers["X-Staff-User-Id"].FirstOrDefault(), NumberStyles.None, CultureInfo.InvariantCulture, out var staffUserId) || staffUserId <= 0)
            return null;
        return await FromStaffIdAsync(connection, transaction, staffUserId, cancellationToken);
    }

    public static async Task<FrontDeskBranchActor?> FromStaffIdAsync(SqlConnection connection, SqlTransaction? transaction, int staffUserId, CancellationToken cancellationToken)
    {
        if (staffUserId <= 0) return null;
        const string sql = @"SELECT s.StaffUserId,s.Username,s.RoleName,u.BranchId
FROM dbo.StaffUsers s
INNER JOIN dbo.Users u ON u.Username=s.Username
INNER JOIN dbo.Branches b ON b.BranchId=u.BranchId
WHERE s.StaffUserId=@StaffUserId AND s.IsActive=1 AND u.IsActive=1 AND b.Status=N'Active'
AND EXISTS(SELECT 1 FROM dbo.Subscriptions sub WHERE sub.BranchId=u.BranchId AND sub.BillingStatus=N'Active' AND sub.RenewalDate>=CONVERT(date,GETDATE()))
AND s.RoleName IN(N'Front Desk',N'FrontDesk') AND u.Role IN(N'Front Desk',N'FrontDesk');";
        await using var command = transaction == null ? new SqlCommand(sql, connection) : new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@StaffUserId", SqlDbType.Int).Value = staffUserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new FrontDeskBranchActor(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3));
    }
}

internal sealed record FrontDeskBranchActor(int StaffUserId, string Username, string Role, int BranchId);
