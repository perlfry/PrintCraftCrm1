using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/promotions")]
public sealed class AdminPromosDiscountsController : AdminControllerBase
{
    public AdminPromosDiscountsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetPromotions([FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseActionsAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Promotions require a Growth or Enterprise subscription." });
            await using (var expire = new SqlCommand("UPDATE dbo.Promos SET IsActive=0 WHERE IsActive=1 AND ((ExpiryDate IS NOT NULL AND ExpiryDate<CONVERT(date,GETDATE())) OR (UsageLimit IS NOT NULL AND UsedCount>=UsageLimit))", actor.Connection))
                await expire.ExecuteNonQueryAsync(cancellationToken);
            const string sql = "SELECT p.PromoId,p.PromoCode,p.Description,p.RetentionReason,p.DiscountType,p.DiscountValue,p.DiscountPercent,p.MinOrderAmount,p.MinimumSpend,p.UsageLimit,p.UsedCount,p.StartDate,COALESCE(p.ExpiryDate,p.StartDate,p.CreatedAt) ExpiryDate,p.EligibleBranchId,b.BranchName EligibleBranch,p.IsActive,CASE WHEN (p.ExpiryDate IS NOT NULL AND p.ExpiryDate<CONVERT(date,GETDATE())) OR (p.UsageLimit IS NOT NULL AND p.UsedCount>=p.UsageLimit) THEN N'Expired' WHEN p.StartDate>GETDATE() THEN N'Scheduled' WHEN p.IsActive=0 THEN N'Inactive' ELSE N'Active' END Status,CASE WHEN p.DiscountType IN(N'Fixed',N'Fixed PHP') THEN N'PHP ' ELSE N'' END+FORMAT(p.DiscountValue,N'0.##',N'en-US')+CASE WHEN p.DiscountType IN(N'Fixed',N'Fixed PHP') THEN N'' ELSE N'%' END DiscountLabel,CONCAT(ISNULL(p.UsedCount,0),N' / ',COALESCE(CONVERT(NVARCHAR(20),p.UsageLimit),N'No limit')) UsageDisplay FROM dbo.Promos p LEFT JOIN dbo.Branches b ON b.BranchId=p.EligibleBranchId ORDER BY p.CreatedAt DESC,p.PromoCode";
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Promotions could not be loaded"); }
    }

    [HttpPut]
    public async Task<IActionResult> SavePromotion([FromBody] AdminModuleSaveRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest(new { error = "Promotion details are required." });
        var code = Text(request, "PromoCode");
        var description = Text(request, "Description");
        var retentionReason = Text(request, "RetentionReason");
        var discountType = Text(request, "DiscountType");
        var discountValue = Number(request, "DiscountValue");
        var startDate = Date(request, "StartDate");
        var expiryDate = Date(request, "ExpiryDate");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(retentionReason)) return BadRequest(new { error = "Promotion name, promo code, and retention/campaign reason are required." });
        if (retentionReason.Length > 430) return BadRequest(new { error = "The retention/campaign reason cannot exceed 430 characters." });
        if (string.IsNullOrWhiteSpace(Text(request, "StartDate")) || string.IsNullOrWhiteSpace(Text(request, "ExpiryDate"))) return BadRequest(new { error = "Promotion start and end dates are required." });
        if (discountType is not ("Percent" or "Percentage" or "Fixed" or "Fixed PHP" or "Fixed Amount")) return BadRequest(new { error = "Choose Percentage or Fixed Amount as the discount type." });
        if (discountValue <= 0m || ((discountType is "Percent" or "Percentage") && discountValue > 100m)) return BadRequest(new { error = "Enter a valid discount value; percentage discounts cannot exceed 100%." });
        if (Number(request, "MinimumSpend") < 0m || Integer(request, "UsageLimit") < 0) return BadRequest(new { error = "Minimum spend and usage limit cannot be negative." });
        if (expiryDate < startDate) return BadRequest(new { error = "The end date cannot be earlier than the start date." });
        try
        {
            await using var actor = await OpenAdminContextAsync(request.AdminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseActionsAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Promotions require a Growth or Enterprise subscription." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            if (discountType == "Fixed") discountType = "Fixed PHP";
            if (discountType == "Fixed Amount") discountType = "Fixed PHP";
            if (discountType == "Percentage") discountType = "Percent";
            var expiry = expiryDate.Date.AddDays(1).AddTicks(-1);
            var sql = request.Id == 0
                ? "INSERT dbo.Promos(PromoCode,Description,RetentionReason,DiscountPercent,IsActive,CreatedAt,DiscountType,DiscountValue,MinOrderAmount,MinimumSpend,UsageLimit,StartDate,ExpiryDate,EligibleBranchId) VALUES(@Code,@Description,@Reason,@Percent,@Active,SYSUTCDATETIME(),@Type,@Value,@Minimum,@Minimum,@Limit,@Start,@End,@Branch); SELECT CONVERT(int,SCOPE_IDENTITY());"
                : "UPDATE dbo.Promos SET PromoCode=@Code,Description=@Description,RetentionReason=@Reason,DiscountPercent=CASE WHEN @Type=N'Percent' THEN @Value ELSE 0 END,DiscountType=@Type,DiscountValue=@Value,MinOrderAmount=@Minimum,MinimumSpend=@Minimum,UsageLimit=@Limit,StartDate=@Start,ExpiryDate=@End,EligibleBranchId=@Branch,IsActive=CASE WHEN @Active=1 AND @End>=CONVERT(date,GETDATE()) AND (@Limit IS NULL OR UsedCount<@Limit) THEN 1 ELSE 0 END WHERE PromoId=@Id; SELECT CASE WHEN @@ROWCOUNT=1 THEN @Id ELSE NULL END";
            await using var command = new SqlCommand(sql, actor.Connection, transaction);
            command.Parameters.AddWithValue("@Code", code.Trim().ToUpperInvariant());
            command.Parameters.AddWithValue("@Description", description.Trim());
            command.Parameters.AddWithValue("@Reason", retentionReason);
            command.Parameters.AddWithValue("@Percent", discountType == "Percent" ? discountValue : 0m);
            command.Parameters.AddWithValue("@Active", Bool(request, "IsActive") && expiryDate >= DateTime.Today);
            command.Parameters.AddWithValue("@Type", discountType);
            command.Parameters.AddWithValue("@Value", discountValue);
            command.Parameters.AddWithValue("@Minimum", Number(request, "MinimumSpend"));
            command.Parameters.AddWithValue("@Limit", (object?)NullableInteger(request, "UsageLimit") ?? DBNull.Value);
            command.Parameters.AddWithValue("@Start", startDate);
            command.Parameters.AddWithValue("@End", expiry);
            command.Parameters.AddWithValue("@Branch", (object?)NullableInteger(request, "EligibleBranchId") ?? DBNull.Value);
            command.Parameters.AddWithValue("@Id", request.Id);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result == null || result == DBNull.Value) return NotFound(new { error = "The selected promotion no longer exists." });
            var promoId = Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture);
            await AuditAsync(actor.Connection, transaction, actor, "Promos & Discounts", request.Id == 0 ? "Promotion created" : "Promotion updated", cancellationToken, "Retention / campaign reason: " + retentionReason);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true, id = promoId });
        }
        catch (Exception exception) { return ServiceError(exception, "Promotion could not be saved"); }
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> ArchivePromotion(int id, [FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseActionsAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Promotions require a Growth or Enterprise subscription." });
            if (id <= 0) return BadRequest(new { error = "A valid promotion ID is required." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var affected = await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.Promos SET IsActive=0 WHERE PromoId=@Id", cancellationToken, ("@Id", id));
            if (affected != 1) return NotFound(new { error = "The selected promotion no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Promos & Discounts", "Promotion archived", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { archived = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Promotion could not be archived"); }
    }
}
