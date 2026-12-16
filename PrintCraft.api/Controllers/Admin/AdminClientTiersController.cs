using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/client-tiers")]
public sealed class AdminClientTiersController : AdminControllerBase
{
    public AdminClientTiersController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetClientTiers([FromQuery] int adminUserId, [FromQuery] string? tab, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            var sql = tab == "Client assignments"
                ? @"SELECT TOP(1000) c.ClientId,c.TierId,c.ClientCode,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) ClientName,c.LoyaltyPoints AvailablePoints,
ISNULL(spend.LifetimeSpend,0) LifetimeSpend,COALESCE(assigned.TierName,earned.TierName,N'Standard') AssignedTier,COALESCE(assigned.DiscountRate,earned.DiscountRate,0) DiscountRate
FROM dbo.Clients c OUTER APPLY(SELECT ISNULL(SUM(o.TotalAmount),0) LifetimeSpend FROM dbo.PrintOrders o WHERE o.ClientId=c.ClientId) spend
LEFT JOIN dbo.ClientTiers assigned ON assigned.TierId=c.TierId AND assigned.IsActive=1
OUTER APPLY(SELECT TOP(1) t.TierName,t.DiscountRate FROM dbo.ClientTiers t WHERE t.IsActive=1 AND t.MinAnnualSpend<=spend.LifetimeSpend ORDER BY t.MinAnnualSpend DESC,t.TierId DESC) earned
WHERE c.IsActive=1 ORDER BY spend.LifetimeSpend DESC,c.ClientCode"
                : @"SELECT t.TierId,t.TierName,t.TierCode,t.MinAnnualSpend,t.DiscountRate,t.PointsMultiplier,t.EligibleServices,t.CreditTerms,t.CreditLimit,t.IsActive,CASE WHEN t.IsActive=1 THEN N'Active' ELSE N'Archived' END Status,ISNULL(a.ClientCount,0) ClientCount
FROM dbo.ClientTiers t OUTER APPLY(SELECT COUNT(1) ClientCount FROM dbo.Clients c OUTER APPLY(SELECT ISNULL(SUM(o.TotalAmount),0) LifetimeSpend FROM dbo.PrintOrders o WHERE o.ClientId=c.ClientId) spend LEFT JOIN dbo.ClientTiers assigned ON assigned.TierId=c.TierId AND assigned.IsActive=1 OUTER APPLY(SELECT TOP(1) automatic.TierId FROM dbo.ClientTiers automatic WHERE automatic.IsActive=1 AND automatic.MinAnnualSpend<=spend.LifetimeSpend ORDER BY automatic.MinAnnualSpend DESC,automatic.TierId DESC) earned WHERE c.IsActive=1 AND COALESCE(assigned.TierId,earned.TierId)=t.TierId) a ORDER BY t.MinAnnualSpend";
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Client tiers could not be loaded"); }
    }

    [HttpPut]
    public async Task<IActionResult> SaveClientTier([FromBody] AdminModuleSaveRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest(new { error = "Client tier details are required." });
        try
        {
            await using var actor = await OpenAdminContextAsync(request.AdminUserId, cancellationToken);
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var name = Text(request, "TierName");
            var minimumSpend = Number(request, "MinAnnualSpend");
            var discount = Number(request, "DiscountRate");
            var multiplier = Number(request, "PointsMultiplier");
            var services = Text(request, "EligibleServices");
            if (string.IsNullOrWhiteSpace(name) || name.Length > 60 || minimumSpend < 0 || discount < 0 || discount > 100 || multiplier <= 0 || multiplier > 100 || services.Length > 250)
                return BadRequest(new { error = "Enter a tier name, non-negative minimum spend, discount from 0 to 100%, positive points multiplier, and valid eligible services." });
            var code = Text(request, "TierCode");
            if (string.IsNullOrWhiteSpace(code) && request.Id == 0)
            {
                var existing = await QueryAsync(actor.Connection, "SELECT ISNULL(MAX(TierId),0)+1 NextTierId FROM dbo.ClientTiers", cancellationToken, transaction);
                var nextTierId = existing.Count == 0 ? 1 : Convert.ToInt32(existing[0]["NextTierId"], System.Globalization.CultureInfo.InvariantCulture);
                code = "TIER-" + nextTierId.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(3, '0');
            }
            if (code.Length > 20) return BadRequest(new { error = "Tier code must be 20 characters or fewer." });
            var sql = request.Id == 0
                ? "INSERT dbo.ClientTiers(TierCode,TierName,MinAnnualSpend,CreditTerms,CreditLimit,DiscountRate,PointsMultiplier,EligibleServices,IsActive) VALUES(@Code,@Name,@Spend,N'Standard',0,@Discount,@Multiplier,@Services,@Active); SELECT CONVERT(int,SCOPE_IDENTITY());"
                : "UPDATE dbo.ClientTiers SET TierCode=@Code,TierName=@Name,MinAnnualSpend=@Spend,DiscountRate=@Discount,PointsMultiplier=@Multiplier,EligibleServices=@Services,IsActive=@Active WHERE TierId=@Id; SELECT CASE WHEN @@ROWCOUNT=1 THEN @Id ELSE NULL END";
            await using var command = new SqlCommand(sql, actor.Connection, transaction);
            command.Parameters.AddWithValue("@Code", code);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Spend", minimumSpend);
            command.Parameters.AddWithValue("@Discount", discount);
            command.Parameters.AddWithValue("@Multiplier", multiplier);
            command.Parameters.AddWithValue("@Services", string.IsNullOrWhiteSpace(services) ? "All services" : services);
            command.Parameters.AddWithValue("@Active", Bool(request, "IsActive"));
            command.Parameters.AddWithValue("@Id", request.Id);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result == null || result == DBNull.Value) return NotFound(new { error = "The selected client tier no longer exists." });
            var tierId = Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture);
            await AuditAsync(actor.Connection, transaction, actor, "Client Tiers", request.Id == 0 ? "Tier created" : "Tier updated", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true, id = tierId });
        }
        catch (Exception exception) { return ServiceError(exception, "Client tier could not be saved"); }
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> ArchiveClientTier(int id, [FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (id <= 0) return BadRequest(new { error = "A valid tier ID is required." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var affected = await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.ClientTiers SET IsActive=0 WHERE TierId=@Id", cancellationToken, ("@Id", id));
            if (affected != 1) return NotFound(new { error = "The selected client tier no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Client Tiers", "Tier archived", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { archived = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Client tier could not be archived"); }
    }
}
