using System.Globalization;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Services;

internal static class SubscriptionFeatureAccess
{
    public static async Task<string> GetActivePlanTierAsync(SqlConnection connection, int? branchId, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        const string sql = "SELECT TOP(1) PlanTier FROM dbo.Subscriptions WHERE BillingStatus IN(N'Active',N'Renewal due') AND RenewalDate>=CONVERT(date,GETDATE()) ORDER BY RenewalDate DESC,SubscriptionId DESC;";
        await using var command = transaction == null ? new SqlCommand(sql, connection) : new SqlCommand(sql, connection, transaction);
        var planTier = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(planTier) ? "Starter" : planTier;
    }

    public static async Task<bool> CanUseActionsAsync(SqlConnection connection, int? branchId, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        var planTier = await GetActivePlanTierAsync(connection, branchId, transaction, cancellationToken);
        return IsGrowthOrEnterprise(planTier);
    }

    public static async Task<bool> CanUseBusinessIntelligenceAsync(SqlConnection connection, int? branchId, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        var planTier = await GetActivePlanTierAsync(connection, branchId, transaction, cancellationToken);
        return IsGrowthOrEnterprise(planTier);
    }

    public static async Task<bool> CanUseBranchingAsync(SqlConnection connection, int? branchId, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        var planTier = await GetActivePlanTierAsync(connection, branchId, transaction, cancellationToken);
        return string.Equals(planTier, "Enterprise", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsGrowthOrEnterprise(string planTier)
    {
        return string.Equals(planTier, "Growth", StringComparison.OrdinalIgnoreCase)
            || string.Equals(planTier, "Enterprise", StringComparison.OrdinalIgnoreCase);
    }
}