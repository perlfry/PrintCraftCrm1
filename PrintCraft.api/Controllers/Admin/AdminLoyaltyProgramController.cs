using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Globalization;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/loyalty")]
public sealed class AdminLoyaltyProgramController : AdminControllerBase
{
    public AdminLoyaltyProgramController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetLoyaltyProgram([FromQuery] int adminUserId, [FromQuery] string? tab, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseActionsAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Loyalty features require a Growth or Enterprise subscription." });
            await ExpireRewardsAsync(actor.Connection, null, cancellationToken);
            var sql = tab == "Client leaderboard"
                ? "SELECT TOP(100) ROW_NUMBER() OVER(ORDER BY c.LoyaltyPoints DESC,c.ClientCode) Rank,c.ClientCode,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) ClientName,COALESCE(assigned.TierName,earned.TierName,N'Standard') TierCode,c.LoyaltyPoints AvailablePoints FROM dbo.Clients c OUTER APPLY(SELECT TOP(1) t.TierName FROM dbo.ClientTiers t WHERE t.TierId=c.TierId AND t.IsActive=1) assigned OUTER APPLY(SELECT TOP(1) t.TierName FROM dbo.ClientTiers t WHERE t.IsActive=1 AND t.MinAnnualSpend<=ISNULL(c.LifetimeSpend,0) ORDER BY t.MinAnnualSpend DESC,t.TierId DESC) earned WHERE c.IsActive=1 ORDER BY c.LoyaltyPoints DESC,c.ClientCode"
                : "SELECT lt.LoyaltyTierId,lt.TierCode,lt.DiscountPercent,lt.RequiredPoints,lt.PointsEarnPer100,lt.MinimumOrder,lt.ValidityDays,lt.StartDate,lt.ExpiryDate,lt.RetentionReason,lt.IsActive,CASE WHEN lt.ExpiryDate IS NOT NULL AND GETDATE()>lt.ExpiryDate THEN N'Expired' WHEN lt.IsActive=1 THEN N'Active' ELSE N'Deactivated' END Status,(SELECT COUNT(1) FROM dbo.PaymentTransactions p WHERE p.LoyaltyRewardId=lt.LoyaltyTierId AND p.LoyaltyRewardRedeemed=1) Redeemed FROM dbo.LoyaltyTiers lt ORDER BY lt.RequiredPoints,lt.TierCode";
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Loyalty program could not be loaded"); }
    }

    [HttpPut]
    public async Task<IActionResult> SaveLoyaltyTier([FromBody] AdminModuleSaveRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest(new { error = "Loyalty tier details are required." });
        if (string.IsNullOrWhiteSpace(Text(request, "TierCode"))) return BadRequest(new { error = "Reward code is required." });
        if (string.IsNullOrWhiteSpace(Text(request, "RetentionReason"))) return BadRequest(new { error = "A retention/reward reason is required." });
        if (Text(request, "RetentionReason").Length > 430) return BadRequest(new { error = "The retention/reward reason cannot exceed 430 characters." });
        if (Integer(request, "RequiredPoints") <= 0 || Integer(request, "ValidityDays") <= 0 || Number(request, "MinimumOrder") < 0m || Number(request, "DiscountPercent") <= 0m || Number(request, "DiscountPercent") > 100m)
            return BadRequest(new { error = "Enter a valid points threshold, discount percentage (up to 100%), minimum order, and validity period." });
        if (!DateTime.TryParse(Text(request, "StartDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var startDate) || !DateTime.TryParse(Text(request, "ExpiryDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiryDate) || expiryDate.Date < startDate.Date)
            return BadRequest(new { error = "Enter a valid reward start and expiry date; expiry cannot precede the start date." });
        if (Text(request, "TierCode").Trim().Length > 20) return BadRequest(new { error = "Reward codes cannot exceed 20 characters." });
        try
        {
            await using var actor = await OpenAdminContextAsync(request.AdminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseActionsAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Loyalty features require a Growth or Enterprise subscription." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            await ExpireRewardsAsync(actor.Connection, transaction, cancellationToken);
            var sql = request.Id == 0
                ? "INSERT dbo.LoyaltyTiers(TierCode,DiscountPercent,RequiredPoints,PointsEarnPer100,MinimumOrder,ValidityDays,StartDate,ExpiryDate,RetentionReason,IsActive) VALUES(@Code,@Discount,@Points,1,@Minimum,@Validity,@Start,@Expiry,@Reason,@Active); SELECT CONVERT(int,SCOPE_IDENTITY());"
                : "UPDATE dbo.LoyaltyTiers SET TierCode=@Code,DiscountPercent=@Discount,RequiredPoints=@Points,MinimumOrder=@Minimum,ValidityDays=@Validity,StartDate=@Start,ExpiryDate=@Expiry,RetentionReason=@Reason,IsActive=@Active WHERE LoyaltyTierId=@Id; SELECT CASE WHEN @@ROWCOUNT=1 THEN @Id ELSE NULL END";
            await using var command = new SqlCommand(sql, actor.Connection, transaction);
            command.Parameters.AddWithValue("@Code", Text(request, "TierCode").Trim().ToUpperInvariant());
            command.Parameters.AddWithValue("@Discount", Number(request, "DiscountPercent"));
            command.Parameters.AddWithValue("@Points", Integer(request, "RequiredPoints"));
            command.Parameters.AddWithValue("@Minimum", Number(request, "MinimumOrder"));
            command.Parameters.AddWithValue("@Validity", Integer(request, "ValidityDays"));
            command.Parameters.AddWithValue("@Start", startDate.Date);
            command.Parameters.AddWithValue("@Expiry", expiryDate.Date.AddDays(1).AddTicks(-1));
            command.Parameters.AddWithValue("@Reason", Text(request, "RetentionReason"));
            command.Parameters.AddWithValue("@Active", Bool(request, "IsActive"));
            command.Parameters.AddWithValue("@Id", request.Id);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result == null || result == DBNull.Value) return NotFound(new { error = "The selected loyalty tier no longer exists." });
            var tierId = Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture);
            await AuditAsync(actor.Connection, transaction, actor, "Loyalty Program", request.Id == 0 ? "Loyalty tier created" : "Loyalty tier updated", cancellationToken, "Retention / reward reason: " + Text(request, "RetentionReason"));
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true, id = tierId });
        }

        catch (Exception exception) { return ServiceError(exception, "Loyalty tier could not be saved"); }
    }
    private static async Task ExpireRewardsAsync(SqlConnection connection, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("UPDATE dbo.LoyaltyTiers SET IsActive=0 WHERE IsActive=1 AND ExpiryDate IS NOT NULL AND GETDATE()>ExpiryDate", connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> ArchiveLoyaltyTier(int id, [FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseActionsAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Loyalty features require a Growth or Enterprise subscription." });
            if (id <= 0) return BadRequest(new { error = "A valid loyalty tier ID is required." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var affected = await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.LoyaltyTiers SET IsActive=0 WHERE LoyaltyTierId=@Id", cancellationToken, ("@Id", id));
            if (affected != 1) return NotFound(new { error = "The selected loyalty tier no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Loyalty Program", "Loyalty tier archived", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { archived = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Loyalty tier could not be archived"); }
    }
}
