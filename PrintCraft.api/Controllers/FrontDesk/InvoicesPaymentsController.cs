using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.FrontDesk;

[ApiController]
[Route("api/frontdesk/invoices-payments")]
public sealed class InvoicesPaymentsController : ControllerBase
{
    private readonly IConfiguration configuration;

    public InvoicesPaymentsController(IConfiguration configuration) => this.configuration = configuration;

    [HttpGet]
    public async Task<IActionResult> GetInvoices([FromQuery] string? search, [FromQuery] string? status, [FromQuery] string? tab, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "A signed-in Front Desk account assigned to an active branch is required.");
            const string sql = @"
SELECT p.PaymentTransactionId AS PaymentId,p.InvoiceNumber AS ReceiptNumber,p.PromoId,pr.PromoCode,
       o.PrintOrderId,o.TicketNumber,o.BranchId,o.ClientId,
       LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
       p.Subtotal,p.NetTotal AS InvoiceTotal,p.PromoDiscount AS DiscountApplied,p.LoyaltyPointsRedeemed,
       p.AmountPaid,p.ChangeAmount AS ChangeDue,p.BalanceRemaining,p.PaymentMethod,
       p.IsArchived,p.BillingNotes,o.DueDate,p.PaidAt AS CreatedAt,
       CASE WHEN p.InvoiceStatus IN (N'Voided',N'Refunded',N'Partially Refunded') THEN p.InvoiceStatus
            WHEN p.BalanceRemaining<=0 THEN N'Paid' WHEN p.AmountPaid>0 THEN N'Partial'
            WHEN p.InvoiceStatus=N'Pending' THEN N'Pending'
            WHEN p.AmountPaid=0 AND o.DueDate<CONVERT(date,GETDATE()) THEN N'Overdue' ELSE N'Unpaid' END AS PaymentStatus
FROM dbo.PaymentTransactions AS p
INNER JOIN dbo.PrintOrders AS o ON o.PrintOrderId=p.PrintOrderId
INNER JOIN dbo.Clients AS c ON c.ClientId=o.ClientId
LEFT JOIN dbo.Promos AS pr ON pr.PromoId=p.PromoId
WHERE (@Search=N'' OR p.InvoiceNumber LIKE @Like OR o.TicketNumber LIKE @Like OR
       c.FirstName LIKE @Like OR c.MiddleName LIKE @Like OR c.LastName LIKE @Like OR c.CompanyName LIKE @Like OR p.PaymentMethod LIKE @Like)
   AND o.BranchId=@BranchId
   AND ((@Archived=1 AND ISNULL(p.IsArchived,0)=1) OR (@Archived=0 AND ISNULL(p.IsArchived,0)=0))
  AND (@Status=N'All statuses' OR @Status=N'' OR
       (@Status=N'Paid' AND p.BalanceRemaining<=0 AND p.InvoiceStatus NOT IN (N'Voided',N'Refunded',N'Partially Refunded')) OR
       (@Status=N'Pending' AND (p.InvoiceStatus=N'Pending' OR (p.AmountPaid>0 AND p.BalanceRemaining>0))) OR
       (@Status=N'Unpaid' AND p.AmountPaid=0 AND ISNULL(p.InvoiceStatus,N'')<>N'Pending'))
  AND (@Tab=N'All invoices' OR @Tab=N'' OR
       (@Tab=N'Unpaid' AND p.AmountPaid=0 AND p.InvoiceStatus<>N'Pending') OR
       (@Tab=N'Pending' AND (p.InvoiceStatus=N'Pending' OR (p.AmountPaid>0 AND p.BalanceRemaining>0))) OR
       (@Tab=N'Paid' AND p.BalanceRemaining<=0 AND p.InvoiceStatus NOT IN (N'Voided',N'Refunded',N'Partially Refunded')) OR
       (@Tab=N'Unpaid / Partial' AND p.BalanceRemaining>0 AND p.InvoiceStatus NOT IN (N'Voided',N'Refunded')) OR
       (@Tab=N'Paid Today' AND CONVERT(date,p.PaidAt)=CONVERT(date,GETDATE()) AND p.AmountPaid>0 AND p.BalanceRemaining<=0 AND p.InvoiceStatus NOT IN(N'Voided',N'Refunded',N'Partially Refunded')))
ORDER BY p.PaidAt DESC";
            var invoices = new List<InvoiceRecord>();
            await using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = string.IsNullOrWhiteSpace(search) ? string.Empty : search.Trim();
                command.Parameters.Add("@Like", SqlDbType.NVarChar, 302).Value = string.IsNullOrWhiteSpace(search) ? string.Empty : "%" + search.Trim() + "%";
                command.Parameters.Add("@Archived", SqlDbType.Bit).Value = string.Equals(tab, "Archived", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Archived", StringComparison.OrdinalIgnoreCase);
                command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = status ?? "All statuses";
                command.Parameters.Add("@Tab", SqlDbType.NVarChar, 30).Value = string.Equals(tab, "Archived", StringComparison.OrdinalIgnoreCase) ? "All invoices" : tab ?? "All invoices";
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken)) invoices.Add(await ReadInvoice(reader));
            }
            var metrics = await ReadMetrics(connection, actor.BranchId, cancellationToken);
            var archivedCount = await ScalarInt(connection, "SELECT COUNT(1) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND ISNULL(p.IsArchived,0)=1", cancellationToken, P("@BranchId", actor.BranchId));
            return Ok(new InvoiceRegisterResponse { Invoices = invoices, Metrics = metrics, ArchivedCount = archivedCount });
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    [HttpGet("checkout/promos")]
    public async Task<IActionResult> GetEligiblePromos([FromQuery] int printOrderId, CancellationToken cancellationToken)
    {
        if (printOrderId <= 0) return Problem(statusCode: 400, title: "Print order required", detail: "Select a print order before loading eligible promos.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "A signed-in Front Desk account assigned to an active branch is required.");
            var canUseActions = await SubscriptionFeatureAccess.CanUseActionsAsync(connection, actor.BranchId, null, cancellationToken);
            var order = await ReadOrder(connection, null, printOrderId, actor.BranchId, cancellationToken);
            if (order == null) return NotFound(new { message = "The selected print order is no longer available." });
            if (!canUseActions) return Ok(new PromoLookupResponse());
            await ExpirePromosAsync(connection, null, cancellationToken);
            const string sql = @"SELECT PromoId,PromoCode,DiscountType,DiscountValue,DiscountPercent,
COALESCE(NULLIF(MinimumSpend,0),MinOrderAmount,0) AS MinimumSpend
FROM dbo.Promos
WHERE IsActive=1 AND GETDATE()>=COALESCE(StartDate,CreatedAt)
AND (ExpiryDate IS NULL OR GETDATE()<DATEADD(day,1,CONVERT(date,ExpiryDate)))
AND (UsageLimit IS NULL OR UsedCount<UsageLimit)
AND @Subtotal>=COALESCE(NULLIF(MinimumSpend,0),MinOrderAmount,0)
AND (EligibleBranchId IS NULL OR EligibleBranchId=@BranchId)
ORDER BY PromoCode;";
            var promos = new List<PromoOption>();
            await using var command = new SqlCommand(sql, connection);
            AddMoney(command, "@Subtotal", order.TotalAmount);
            command.Parameters.Add("@BranchId", SqlDbType.Int).Value = order.BranchId;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                promos.Add(new PromoOption { PromoId = reader.GetInt32(0), PromoCode = reader.GetString(1), DiscountType = reader.IsDBNull(2) ? string.Empty : reader.GetString(2), DiscountValue = reader.IsDBNull(3) ? 0m : reader.GetDecimal(3), DiscountPercent = reader.IsDBNull(4) ? 0m : reader.GetDecimal(4), MinimumSpend = reader.IsDBNull(5) ? 0m : reader.GetDecimal(5) });
            return Ok(new PromoLookupResponse { Promos = promos });
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    [HttpGet("lookups")]
    public async Task<IActionResult> GetCheckoutLookups(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "A signed-in Front Desk account assigned to an active branch is required.");
            const string sql = @"SELECT o.PrintOrderId,o.TicketNumber,o.ClientId,o.BranchId,
 LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
 o.ProductCategory,o.TotalAmount,c.LoyaltyPoints,o.DueDate,o.Status
FROM dbo.PrintOrders o INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId
 WHERE o.BranchId=@BranchId AND ISNULL(o.IsArchived,0)=0 AND ISNULL(o.Status,N'') NOT LIKE N'Archived|%'
 AND COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Ready for Pickup',N'ReadyForPickup',N'Completed')
 AND NOT EXISTS(SELECT 1 FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND ISNULL(p.IsArchived,0)=0 AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded'))
ORDER BY o.CreatedAt DESC";
            var orders = new List<CheckoutOrder>();
            await using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken)) orders.Add(new CheckoutOrder { PrintOrderId = reader.GetInt32(0), TicketNumber = reader.GetString(1), ClientId = reader.GetInt32(2), BranchId = reader.GetInt32(3), ClientName = reader.GetString(4), ProductCategory = reader.GetString(5), TotalAmount = reader.GetDecimal(6), LoyaltyPoints = IntegerValue(reader, 7), DueDate = reader.IsDBNull(8) ? null : reader.GetDateTime(8), Status = reader.GetString(9) });
            }
            return Ok(new CheckoutLookupResponse { Orders = orders });
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    [HttpGet("checkout/offers")]
    public async Task<IActionResult> GetOffers([FromQuery] int printOrderId, [FromQuery] string? promoCode, [FromQuery] int rewardId = 0, CancellationToken cancellationToken = default)
    {
        if (printOrderId <= 0 || rewardId < 0) return Problem(statusCode: 400, title: "Invalid offer request", detail: "Select a valid print order and loyalty reward.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "A signed-in Front Desk account assigned to an active branch is required.");
            var canUseActions = await SubscriptionFeatureAccess.CanUseActionsAsync(connection, actor.BranchId, null, cancellationToken);
            if (canUseActions)
            {
                await ExpirePromosAsync(connection, null, cancellationToken);
                await ExpireLoyaltyRewardsAsync(connection, null, cancellationToken);
            }
            var order = await ReadOrder(connection, null, printOrderId, actor.BranchId, cancellationToken);
            if (order == null) return NotFound(new { message = "The print order is no longer available." });
            var offer = await EvaluateOffer(connection, null, order, canUseActions ? promoCode ?? string.Empty : string.Empty, canUseActions ? rewardId : 0, canUseActions, cancellationToken);
            if (!canUseActions) offer.LoyaltyPoints = 0;
            var rewards = canUseActions ? await ReadRewards(connection, order.ClientId, order.TotalAmount, cancellationToken) : new List<RewardOption>();
            return Ok(new OfferResponse { Offer = offer, Rewards = rewards });
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    [HttpPost]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (request.PrintOrderId <= 0) return Problem(statusCode: 400, title: "Print order required", detail: "Select a print order before generating the invoice.");
        if (request.InvoiceDate == default || request.DueDate == default) return Problem(statusCode: 400, title: "Invoice dates required", detail: "Enter valid invoice and due dates.");
        if (request.DueDate.Date < request.InvoiceDate.Date) return Problem(statusCode: 400, title: "Invalid due date", detail: "The due date cannot be earlier than the invoice date.");
        if (request.Status is not ("Unpaid" or "Pending")) return Problem(statusCode: 400, title: "Invalid invoice status", detail: "Choose Unpaid or Pending.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var canUseActions = await SubscriptionFeatureAccess.CanUseActionsAsync(connection, staff.BranchId, transaction, cancellationToken);
            if (!canUseActions && (!string.IsNullOrWhiteSpace(request.PromoCode) || request.RewardId > 0))
                return Problem(statusCode: 403, title: "Subscription feature unavailable", detail: "Promotions and loyalty rewards require a Growth or Enterprise subscription.");
            if (canUseActions)
            {
                await ExpirePromosAsync(connection, transaction, cancellationToken);
                await ExpireLoyaltyRewardsAsync(connection, transaction, cancellationToken);
            }
            if (await ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.PaymentTransactions WITH (UPDLOCK,HOLDLOCK) WHERE PrintOrderId=@Id AND ISNULL(IsArchived,0)=0 AND ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')", cancellationToken, P("@Id", request.PrintOrderId)) > 0)
                return Problem(statusCode: 409, title: "Duplicate invoice", detail: "An active invoice already exists for this print order.");
            var order = await ReadOrder(connection, transaction, request.PrintOrderId, staff.BranchId, cancellationToken);
            if (order == null) return NotFound(new { message = "The selected print order no longer exists." });
            if (order.Status.StartsWith("Archived|", StringComparison.OrdinalIgnoreCase) || !IsProductionComplete(order.ProductionStatus, order.Status))
                return Problem(statusCode: 400, title: "Print order unavailable", detail: "An invoice can only be created for an active print order whose production is Ready for Pickup or Completed.");
            var offer = await EvaluateOffer(connection, transaction, order, request.PromoCode ?? string.Empty, request.RewardId, canUseActions, cancellationToken);
            if (!offer.PromoEligible && !string.IsNullOrWhiteSpace(request.PromoCode)) return Problem(statusCode: 400, title: "Promo is not eligible", detail: "The promo is invalid, expired, exhausted, below its minimum spend, or unavailable for this branch.");
            if (!offer.RewardEligible && request.RewardId > 0) return Problem(statusCode: 400, title: "Reward is not eligible", detail: "The selected loyalty reward is inactive, unavailable, or the client has insufficient points.");
            var total = order.TotalAmount - offer.BestDiscount;
            if (total <= 0m) return Problem(statusCode: 400, title: "Invalid invoice total", detail: "The total amount due must be greater than zero.");
            if (offer.DiscountSource == "Promo" && !await CountPromoUsageAsync(connection, transaction, offer.PromoId, order, cancellationToken))
                return Problem(statusCode: 409, title: "Promo no longer eligible", detail: "The promotion is no longer eligible or its usage limit has been reached. No invoice was created.");
            var invoiceCode = "INV-" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant();
            await using (var command = new SqlCommand(@"UPDATE dbo.PrintOrders SET DueDate=@DueDate WHERE PrintOrderId=@OrderId;
INSERT dbo.PaymentTransactions(InvoiceNumber,PrintOrderId,PromoId,Subtotal,PromoDiscount,LoyaltyPointsRedeemed,NetTotal,AmountPaid,ChangeAmount,BalanceRemaining,PaymentMethod,PaidAt,InvoiceStatus,LoyaltyRewardId,DiscountSource,TierMultiplier,PromoUsageCounted,LoyaltyRewardRedeemed,BillingNotes)
VALUES(@Invoice,@OrderId,@PromoId,@Subtotal,@Discount,0,@Net,0,0,@Net,N'Invoice',@InvoiceDate,@Status,@RewardId,@Source,@Multiplier,@PromoCounted,0,@BillingNotes);", connection, transaction))
            {
                command.Parameters.Add("@DueDate", SqlDbType.Date).Value = request.DueDate.Date;
                command.Parameters.Add("@OrderId", SqlDbType.Int).Value = request.PrintOrderId;
                command.Parameters.Add("@Invoice", SqlDbType.NVarChar, 50).Value = invoiceCode;
                command.Parameters.Add("@PromoId", SqlDbType.Int).Value = offer.DiscountSource == "Promo" ? (object)offer.PromoId : DBNull.Value;
                AddMoney(command, "@Subtotal", order.TotalAmount);
                AddMoney(command, "@Discount", offer.BestDiscount);
                AddMoney(command, "@Net", total);
                command.Parameters.Add("@InvoiceDate", SqlDbType.Date).Value = request.InvoiceDate.Date;
                command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = request.Status;
                command.Parameters.Add("@RewardId", SqlDbType.Int).Value = offer.DiscountSource == "Loyalty" ? (object)offer.RewardId : DBNull.Value;
                command.Parameters.Add("@Source", SqlDbType.NVarChar, 20).Value = offer.DiscountSource;
                AddMoney(command, "@Multiplier", offer.TierMultiplier);
                command.Parameters.Add("@PromoCounted", SqlDbType.Bit).Value = offer.DiscountSource == "Promo";
                var billingNotes = offer.DiscountSource == "Promo" ? "Retention / campaign reason: " + offer.PromoRetentionReason : offer.DiscountSource == "Loyalty" ? "Retention / reward reason: " + offer.RewardRetentionReason : string.Empty;
                command.Parameters.Add("@BillingNotes", SqlDbType.NVarChar, 1000).Value = billingNotes.Length == 0 ? (object)DBNull.Value : billingNotes;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await SyncOrderPaymentStatus(connection, transaction, request.PrintOrderId, cancellationToken);
            var auditDetails = "Invoice=" + invoiceCode + "; Discount=" + offer.DiscountSource + " PHP " + offer.BestDiscount.ToString("N2", CultureInfo.InvariantCulture);
            if (offer.DiscountSource == "Promo") auditDetails += "; Promo=" + offer.PromoCode + "; Retention reason=" + offer.PromoRetentionReason;
            if (offer.DiscountSource == "Loyalty") auditDetails += "; Reward=" + offer.RewardCode + "; Retention reason=" + offer.RewardRetentionReason;
            await InsertAudit(connection, transaction, staff, "Invoice created", auditDetails, cancellationToken, branchId: order.BranchId);
            await transaction.CommitAsync(cancellationToken);
            return Created("/api/frontdesk/invoices-payments", new InvoiceMutationResponse { InvoiceCode = invoiceCode });
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    private static async Task ExpirePromosAsync(SqlConnection connection, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.Promos SET IsActive=0 WHERE IsActive=1 AND ((ExpiryDate IS NOT NULL AND ExpiryDate<CONVERT(date,GETDATE())) OR (UsageLimit IS NOT NULL AND UsedCount>=UsageLimit))";
        await using var command = new SqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<bool> CountPromoUsageAsync(SqlConnection connection, SqlTransaction transaction, int promoId, CheckoutOrder order, CancellationToken cancellationToken)
    {
        const string sql = @"UPDATE dbo.Promos WITH (UPDLOCK,HOLDLOCK)
SET UsedCount=UsedCount+1,IsActive=CASE WHEN UsageLimit IS NOT NULL AND UsedCount+1>=UsageLimit THEN 0 ELSE IsActive END
WHERE PromoId=@PromoId AND IsActive=1 AND GETDATE()>=COALESCE(StartDate,CreatedAt)
AND (ExpiryDate IS NULL OR GETDATE()<DATEADD(day,1,CONVERT(date,ExpiryDate)))
AND (UsageLimit IS NULL OR UsedCount<UsageLimit)
AND @Subtotal>=COALESCE(NULLIF(MinimumSpend,0),MinOrderAmount,0)
AND (EligibleBranchId IS NULL OR EligibleBranchId=@BranchId)";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PromoId", SqlDbType.Int).Value = promoId;
        AddMoney(command, "@Subtotal", order.TotalAmount);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = order.BranchId;
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateInvoice(int id, [FromBody] UpdateInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (id <= 0 || request.Discount < 0m) return Problem(statusCode: 400, title: "Invalid invoice", detail: "Invoice ID and discount must be valid.");
        if (request.Status is not ("Unpaid" or "Pending" or "Paid")) return Problem(statusCode: 400, title: "Invalid invoice status", detail: "Choose Unpaid, Pending, or Paid.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var invoice = await ReadInvoiceForUpdate(connection, transaction, id, staff.BranchId, cancellationToken);
            if (invoice == null) return NotFound(new { message = "The invoice was not found." });
            var total = invoice.Subtotal - request.Discount;
            if (total <= 0m || total < invoice.AmountPaid) return Problem(statusCode: 400, title: "Invalid invoice total", detail: "The invoice total must be positive and cannot be less than the amount already paid.");
            if (request.Status == "Paid" && total > invoice.AmountPaid) return Problem(statusCode: 400, title: "Invalid invoice status", detail: "An invoice cannot be marked Paid until its balance has been collected.");
            if (request.DueDate == default) return Problem(statusCode: 400, title: "Due date required", detail: "Enter a valid due date.");
            await using (var command = new SqlCommand(@"UPDATE dbo.PaymentTransactions SET PromoDiscount=@Discount,NetTotal=@Total,BalanceRemaining=@Balance,InvoiceStatus=@Status,IsArchived=@Archived,BillingNotes=@Notes WHERE PaymentTransactionId=@Id;
UPDATE dbo.PrintOrders SET DueDate=@DueDate WHERE PrintOrderId=@OrderId;", connection, transaction))
            {
                AddMoney(command, "@Discount", request.Discount);
                AddMoney(command, "@Total", total);
                AddMoney(command, "@Balance", total - invoice.AmountPaid);
                command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = request.Status;
                command.Parameters.Add("@Archived", SqlDbType.Bit).Value = request.IsArchived;
                command.Parameters.Add("@Notes", SqlDbType.NVarChar, 1000).Value = request.BillingNotes ?? string.Empty;
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                command.Parameters.Add("@DueDate", SqlDbType.Date).Value = request.DueDate.Date;
                command.Parameters.Add("@OrderId", SqlDbType.Int).Value = invoice.PrintOrderId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) < 1) return NotFound(new { message = "The invoice was not found." });
            }
            await SyncOrderPaymentStatus(connection, transaction, invoice.PrintOrderId, cancellationToken);
            await InsertAudit(connection, transaction, staff, request.IsArchived ? "Invoice archived" : "Invoice updated", "InvoiceId=" + id.ToString(CultureInfo.InvariantCulture) + "; Status=" + request.Status, cancellationToken, branchId: invoice.BranchId);
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    [HttpPost("{id:int}/payments")]
    public async Task<IActionResult> RecordPayment(int id, [FromBody] RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        if (id <= 0 || request.Amount <= 0m) return Problem(statusCode: 400, title: "Payment required", detail: "Select an invoice and enter a payment greater than zero.");
        if (request.Method is not ("Cash" or "GCash" or "Bank transfer")) return Problem(statusCode: 400, title: "Invalid payment method", detail: "Choose Cash, GCash, or Bank transfer.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var canUseActions = await SubscriptionFeatureAccess.CanUseActionsAsync(connection, staff.BranchId, transaction, cancellationToken);
            if (canUseActions) await ExpireLoyaltyRewardsAsync(connection, transaction, cancellationToken);
            var invoice = await ReadInvoiceForUpdate(connection, transaction, id, staff.BranchId, cancellationToken);
            if (invoice == null || invoice.IsArchived) return NotFound(new { message = "The selected invoice is no longer available for payment." });
            if (invoice.PaymentStatus is "Voided" or "Refunded" or "Partially Refunded") return Problem(statusCode: 400, title: "Invoice unavailable", detail: "This invoice has been voided or refunded and cannot accept a payment.");
            if (request.Amount > invoice.BalanceRemaining) return Problem(statusCode: 400, title: "Payment exceeds balance", detail: "The payment exceeds the invoice balance of PHP " + invoice.BalanceRemaining.ToString("N2", CultureInfo.InvariantCulture) + ".");
            var paid = invoice.AmountPaid + request.Amount;
            var remaining = Math.Max(0m, invoice.NetTotal - paid);
            await using (var command = new SqlCommand(@"INSERT dbo.Payments(PaymentTransactionId,PrintOrderId,BranchId,Amount,Method,ReferenceNo,CreatedBy,CreatedAt)
VALUES(@PaymentId,@OrderId,@BranchId,@Amount,@Method,N'',@Actor,SYSUTCDATETIME());
UPDATE dbo.PaymentTransactions SET AmountPaid=@Paid,ChangeAmount=0,BalanceRemaining=@Balance,InvoiceStatus=CASE WHEN @Balance<=0 THEN N'Paid' ELSE N'Partial' END,PaidAt=SYSUTCDATETIME() WHERE PaymentTransactionId=@PaymentId;", connection, transaction))
            {
                command.Parameters.Add("@PaymentId", SqlDbType.Int).Value = id;
                command.Parameters.Add("@OrderId", SqlDbType.Int).Value = invoice.PrintOrderId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = invoice.BranchId;
                AddMoney(command, "@Amount", request.Amount);
                command.Parameters.Add("@Method", SqlDbType.NVarChar, 30).Value = request.Method;
                command.Parameters.Add("@Actor", SqlDbType.NVarChar, 80).Value = staff.Username;
                AddMoney(command, "@Paid", paid);
                AddMoney(command, "@Balance", remaining);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            if (canUseActions && invoice.PromoId.HasValue && !invoice.PromoUsageCounted)
            {
                const string promoSql = @"UPDATE dbo.Promos WITH (UPDLOCK) SET UsedCount=UsedCount+1 WHERE PromoId=@PromoId AND IsActive=1 AND GETDATE()>=COALESCE(StartDate,CreatedAt) AND (ExpiryDate IS NULL OR GETDATE()<DATEADD(day,1,CONVERT(date,ExpiryDate))) AND (UsageLimit IS NULL OR UsedCount<UsageLimit) AND @Subtotal>=COALESCE(NULLIF(MinimumSpend,0),MinOrderAmount,0) AND (EligibleBranchId IS NULL OR EligibleBranchId=@BranchId)";
                await using var promo = new SqlCommand(promoSql, connection, transaction);
                promo.Parameters.Add("@PromoId", SqlDbType.Int).Value = invoice.PromoId.Value;
                AddMoney(promo, "@Subtotal", invoice.Subtotal);
                promo.Parameters.Add("@BranchId", SqlDbType.Int).Value = invoice.BranchId;
                if (await promo.ExecuteNonQueryAsync(cancellationToken) != 1) return Problem(statusCode: 409, title: "Promo no longer eligible", detail: "The promotion is no longer eligible or its usage limit has been reached. No payment was recorded.");
                await using var counted = new SqlCommand("UPDATE dbo.PaymentTransactions SET PromoUsageCounted=1 WHERE PaymentTransactionId=@Id", connection, transaction);
                counted.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                await counted.ExecuteNonQueryAsync(cancellationToken);
            }
            if (canUseActions && invoice.RewardId.HasValue && !invoice.LoyaltyRewardRedeemed)
            {
                var required = await ScalarInt(connection, transaction, "SELECT RequiredPoints FROM dbo.LoyaltyTiers WITH (UPDLOCK,HOLDLOCK) WHERE LoyaltyTierId=@RewardId AND IsActive=1 AND (StartDate IS NULL OR StartDate<=GETDATE()) AND (ExpiryDate IS NULL OR GETDATE()<=ExpiryDate)", cancellationToken, P("@RewardId", invoice.RewardId.Value));
                await using var redeem = new SqlCommand("UPDATE dbo.Clients SET LoyaltyPoints=LoyaltyPoints-@Points WHERE ClientId=@ClientId AND LoyaltyPoints>=@Points", connection, transaction);
                redeem.Parameters.Add("@Points", SqlDbType.Int).Value = required;
                redeem.Parameters.Add("@ClientId", SqlDbType.Int).Value = invoice.ClientId;
                if (required <= 0 || await redeem.ExecuteNonQueryAsync(cancellationToken) != 1) return Problem(statusCode: 409, title: "Insufficient loyalty points", detail: "The client no longer has enough loyalty points to redeem this reward. No payment was recorded.");
                await using var txn = new SqlCommand(@"INSERT dbo.LoyaltyTransactions(ClientId,PrintOrderId,PaymentTransactionId,Points,TransactionType,Details,CreatedAt) VALUES(@ClientId,@OrderId,@PaymentId,-@Points,N'Reward Redeemed',@Details,SYSUTCDATETIME()); UPDATE dbo.PaymentTransactions SET LoyaltyRewardRedeemed=1,LoyaltyPointsRedeemed=@Points WHERE PaymentTransactionId=@PaymentId", connection, transaction);
                txn.Parameters.Add("@ClientId", SqlDbType.Int).Value = invoice.ClientId;
                txn.Parameters.Add("@OrderId", SqlDbType.Int).Value = invoice.PrintOrderId;
                txn.Parameters.Add("@PaymentId", SqlDbType.Int).Value = id;
                txn.Parameters.Add("@Points", SqlDbType.Int).Value = required;
                txn.Parameters.Add("@Details", SqlDbType.NVarChar, 500).Value = "RewardId=" + invoice.RewardId.Value.ToString(CultureInfo.InvariantCulture) + "; invoice=" + invoice.ReceiptNumber + "; " + invoice.BillingNotes;
                await txn.ExecuteNonQueryAsync(cancellationToken);
            }
            var points = canUseActions && remaining <= 0m ? (int)Math.Floor(Math.Floor(invoice.Subtotal / 100m) * invoice.TierMultiplier) : 0;
            if (canUseActions)
            {
                await using (var loyalty = new SqlCommand(@"UPDATE c SET LifetimeSpend=ISNULL(c.LifetimeSpend,0)+@Amount,LoyaltyPoints=c.LoyaltyPoints+@Points,TierId=CASE WHEN earned.TierId IS NOT NULL AND (currentTier.TierId IS NULL OR earned.MinAnnualSpend>currentTier.MinAnnualSpend) THEN earned.TierId ELSE c.TierId END
FROM dbo.Clients c
LEFT JOIN dbo.ClientTiers currentTier ON currentTier.TierId=c.TierId AND currentTier.IsActive=1
OUTER APPLY(SELECT TOP(1) t.TierId,t.MinAnnualSpend FROM dbo.ClientTiers t WHERE t.IsActive=1 AND t.MinAnnualSpend<=ISNULL(c.LifetimeSpend,0)+@Amount ORDER BY t.MinAnnualSpend DESC,t.TierId DESC) earned
WHERE c.ClientId=@ClientId;
IF @Points>0 INSERT dbo.LoyaltyTransactions(ClientId,PrintOrderId,PaymentTransactionId,Points,TransactionType,Details,CreatedAt) VALUES(@ClientId,@OrderId,@PaymentId,@Points,N'Points Earned',@Details,SYSUTCDATETIME());", connection, transaction))
                {
                    AddMoney(loyalty, "@Amount", request.Amount);
                    loyalty.Parameters.Add("@Points", SqlDbType.Int).Value = points;
                    loyalty.Parameters.Add("@ClientId", SqlDbType.Int).Value = invoice.ClientId;
                    loyalty.Parameters.Add("@OrderId", SqlDbType.Int).Value = invoice.PrintOrderId;
                    loyalty.Parameters.Add("@PaymentId", SqlDbType.Int).Value = id;
                    loyalty.Parameters.Add("@Details", SqlDbType.NVarChar, 500).Value = "Order PHP " + invoice.Subtotal.ToString("N2", CultureInfo.InvariantCulture) + "; invoice=" + invoice.ReceiptNumber;
                    await loyalty.ExecuteNonQueryAsync(cancellationToken);
                }
            }
            else
            {
                await using var lifetimeSpend = new SqlCommand("UPDATE dbo.Clients SET LifetimeSpend=ISNULL(LifetimeSpend,0)+@Amount WHERE ClientId=@ClientId;", connection, transaction);
                AddMoney(lifetimeSpend, "@Amount", request.Amount);
                lifetimeSpend.Parameters.Add("@ClientId", SqlDbType.Int).Value = invoice.ClientId;
                await lifetimeSpend.ExecuteNonQueryAsync(cancellationToken);
            }
            await SyncOrderPaymentStatus(connection, transaction, invoice.PrintOrderId, cancellationToken);
            var paymentAudit = "Invoice=" + invoice.ReceiptNumber + "; Ticket=" + invoice.TicketNumber + "; Amount PHP " + request.Amount.ToString("N2", CultureInfo.InvariantCulture) + "; Points earned=" + points.ToString(CultureInfo.InvariantCulture);
            if (invoice.RewardId.HasValue && !invoice.LoyaltyRewardRedeemed) paymentAudit += "; Loyalty redemption reason=" + invoice.BillingNotes;
            await InsertAudit(connection, transaction, staff, "Payment recorded", paymentAudit, cancellationToken, branchId: invoice.BranchId);
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    [HttpPost("{id:int}/void-refund")]
    public async Task<IActionResult> RequestVoidRefund(int id, [FromBody] VoidRefundRequest request, CancellationToken cancellationToken)
    {
        if (id <= 0 || request.RequestType is not ("Void" or "Refund")) return Problem(statusCode: 400, title: "Invalid request", detail: "Choose a valid active invoice and request type.");
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 250) return Problem(statusCode: 400, title: "Reason required", detail: "A request reason of 1-250 characters is required.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var invoice = await ReadInvoiceForUpdate(connection, transaction, id, staff.BranchId, cancellationToken);
            if (invoice == null || invoice.IsArchived) return NotFound(new { message = "Select an active invoice before requesting a reversal." });
            decimal amount;
            if (request.RequestType == "Void")
            {
                if (invoice.AmountPaid > 0m) return Problem(statusCode: 400, title: "Refund required", detail: "Paid invoices must use a refund request.");
                amount = invoice.NetTotal;
            }
            else
            {
                if (invoice.AmountPaid <= 0m || request.Amount <= 0m || request.Amount > invoice.AmountPaid) return Problem(statusCode: 400, title: "Invalid refund amount", detail: "Refund amount must be greater than zero and cannot exceed the amount paid.");
                amount = request.Amount;
            }
            await using (var command = new SqlCommand(@"INSERT dbo.VoidRefundRequests(BranchId,TicketNumber,InvoiceCode,Amount,RequestType,Reason,RequestedBy,Status,CreatedAt)
VALUES(@BranchId,@Ticket,@Invoice,@Amount,@Type,@Reason,@By,N'Pending',SYSUTCDATETIME());", connection, transaction))
            {
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = invoice.BranchId;
                command.Parameters.Add("@Ticket", SqlDbType.NVarChar, 50).Value = invoice.TicketNumber;
                command.Parameters.Add("@Invoice", SqlDbType.NVarChar, 50).Value = invoice.ReceiptNumber;
                AddMoney(command, "@Amount", amount);
                command.Parameters.Add("@Type", SqlDbType.NVarChar, 20).Value = request.RequestType;
                command.Parameters.Add("@Reason", SqlDbType.NVarChar, 250).Value = request.Reason.Trim();
                command.Parameters.Add("@By", SqlDbType.NVarChar, 80).Value = staff.Username;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await InsertAudit(connection, transaction, staff, "Request submitted", request.RequestType + "; invoice=" + invoice.ReceiptNumber + "; amount PHP " + amount.ToString("N2", CultureInfo.InvariantCulture) + "; reason=" + request.Reason.Trim(), cancellationToken, "Voids & Refunds", invoice.BranchId);
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception exception) { return DatabaseFailure(exception); }
    }

    private static async Task ExpireLoyaltyRewardsAsync(SqlConnection connection, SqlTransaction? transaction, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.LoyaltyTiers SET IsActive=0 WHERE IsActive=1 AND ExpiryDate IS NOT NULL AND GETDATE()>ExpiryDate";
        await using var command = new SqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqlConnection> OpenTenantConnection(CancellationToken cancellationToken)
    {
        var header = Request.Headers["X-Company-Id"].FirstOrDefault();
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        if (!string.IsNullOrWhiteSpace(header) && (!int.TryParse(header, NumberStyles.None, CultureInfo.InvariantCulture, out companyId) || companyId <= 0))
            throw new RequestException(400, "Invalid company header", "X-Company-Id must be a positive integer.");
        var configuredMaster = configuration.GetConnectionString("PrintCraft_local");
        if (string.IsNullOrWhiteSpace(configuredMaster)) throw new InvalidOperationException("ConnectionStrings:PrintCraft_local is not configured.");
        var tenant = DatabaseBootstrapper.ResolveTenantConnectionString(DatabaseBootstrapper.BuildMasterConnectionString(configuredMaster), companyId);
        var connection = new SqlConnection(tenant);
        try { await connection.OpenAsync(cancellationToken); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    private static async Task<CheckoutOrder?> ReadOrder(SqlConnection connection, SqlTransaction? transaction, int id, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT o.PrintOrderId,o.TicketNumber,o.ClientId,o.BranchId,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
 o.ProductCategory,o.TotalAmount,c.LoyaltyPoints,o.DueDate,o.Status,o.ProductionStatus
FROM dbo.PrintOrders o INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId WHERE o.PrintOrderId=@Id AND o.BranchId=@BranchId AND ISNULL(o.IsArchived,0)=0";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new CheckoutOrder { PrintOrderId = reader.GetInt32(0), TicketNumber = reader.GetString(1), ClientId = reader.GetInt32(2), BranchId = reader.GetInt32(3), ClientName = reader.GetString(4), ProductCategory = reader.GetString(5), TotalAmount = reader.GetDecimal(6), LoyaltyPoints = IntegerValue(reader, 7), DueDate = reader.IsDBNull(8) ? null : reader.GetDateTime(8), Status = reader.GetString(9), ProductionStatus = reader.IsDBNull(10) ? string.Empty : reader.GetString(10) };
    }

    private static async Task<CheckoutOffer> EvaluateOffer(SqlConnection connection, SqlTransaction? transaction, CheckoutOrder order, string promoCode, int rewardId, bool canUseActions, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT c.LoyaltyPoints,ISNULL(c.LifetimeSpend,0),COALESCE(assigned.TierName,earned.TierName),ISNULL(COALESCE(assigned.PointsMultiplier,earned.PointsMultiplier),1),
 CAST(CASE WHEN @CanUseActions=0 OR COALESCE(assigned.TierId,earned.TierId) IS NULL OR (ISNULL(COALESCE(assigned.EligibleServices,earned.EligibleServices),N'All services') NOT IN(N'All services',@Category) AND ISNULL(COALESCE(assigned.EligibleServices,earned.EligibleServices),N'All services')<>N'') THEN 0 ELSE @Subtotal*ISNULL(COALESCE(assigned.DiscountRate,earned.DiscountRate),0)/100.0 END AS DECIMAL(18,2)) AS TierDiscount,
p.PromoId,p.PromoCode,
CAST(CASE WHEN @PromoCode=N'' THEN 1 WHEN p.PromoId IS NOT NULL AND p.IsActive=1 AND GETDATE()>=COALESCE(p.StartDate,p.CreatedAt) AND (p.ExpiryDate IS NULL OR GETDATE()<DATEADD(day,1,CONVERT(date,p.ExpiryDate))) AND (p.UsageLimit IS NULL OR p.UsedCount<p.UsageLimit) AND @Subtotal>=COALESCE(NULLIF(p.MinimumSpend,0),p.MinOrderAmount,0) AND (p.EligibleBranchId IS NULL OR p.EligibleBranchId=@BranchId) THEN 1 ELSE 0 END AS BIT) AS PromoEligible,
CAST(CASE WHEN p.PromoId IS NOT NULL AND p.IsActive=1 AND GETDATE()>=COALESCE(p.StartDate,p.CreatedAt) AND (p.ExpiryDate IS NULL OR GETDATE()<DATEADD(day,1,CONVERT(date,p.ExpiryDate))) AND (p.UsageLimit IS NULL OR p.UsedCount<p.UsageLimit) AND @Subtotal>=COALESCE(NULLIF(p.MinimumSpend,0),p.MinOrderAmount,0) AND (p.EligibleBranchId IS NULL OR p.EligibleBranchId=@BranchId) THEN CASE WHEN p.DiscountType IN(N'Fixed',N'Fixed PHP') THEN p.DiscountValue ELSE @Subtotal*COALESCE(NULLIF(p.DiscountValue,0),p.DiscountPercent)/100.0 END ELSE 0 END AS DECIMAL(18,2)) AS PromoDiscount,
r.LoyaltyTierId,r.TierCode,r.RequiredPoints,
 CAST(CASE WHEN @RewardId=0 THEN 1 WHEN r.LoyaltyTierId IS NOT NULL AND r.IsActive=1 AND (r.StartDate IS NULL OR r.StartDate<=GETDATE()) AND (r.ExpiryDate IS NULL OR GETDATE()<=r.ExpiryDate) AND r.RequiredPoints<=c.LoyaltyPoints AND COALESCE(r.MinimumOrder,0)<=@Subtotal THEN 1 ELSE 0 END AS BIT) AS RewardEligible,
   CAST(CASE WHEN r.LoyaltyTierId IS NOT NULL AND r.IsActive=1 AND (r.StartDate IS NULL OR r.StartDate<=GETDATE()) AND (r.ExpiryDate IS NULL OR GETDATE()<=r.ExpiryDate) AND r.RequiredPoints<=c.LoyaltyPoints AND COALESCE(r.MinimumOrder,0)<=@Subtotal THEN @Subtotal*r.DiscountPercent/100.0 ELSE 0 END AS DECIMAL(18,2)) AS RewardDiscount,
 COALESCE(p.RetentionReason,N''),COALESCE(r.RetentionReason,N'')
FROM dbo.Clients c
OUTER APPLY(SELECT TOP(1) ct.TierId,ct.TierName,ct.DiscountRate,ct.PointsMultiplier,ct.EligibleServices FROM dbo.ClientTiers ct WHERE ct.TierId=c.TierId AND ct.IsActive=1) assigned
OUTER APPLY(SELECT TOP(1) ct.TierId,ct.TierName,ct.DiscountRate,ct.PointsMultiplier,ct.EligibleServices FROM dbo.ClientTiers ct WHERE ct.IsActive=1 AND ct.MinAnnualSpend<=ISNULL(c.LifetimeSpend,0) ORDER BY ct.MinAnnualSpend DESC,ct.TierId DESC) earned
LEFT JOIN dbo.Promos p ON p.PromoCode=@PromoCode
LEFT JOIN dbo.LoyaltyTiers r ON r.LoyaltyTierId=@RewardId
WHERE c.ClientId=@ClientId";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PromoCode", SqlDbType.NVarChar, 50).Value = (promoCode ?? string.Empty).Trim().ToUpperInvariant();
        command.Parameters.Add("@RewardId", SqlDbType.Int).Value = rewardId;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = order.ProductCategory;
        AddMoney(command, "@Subtotal", order.TotalAmount);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = order.BranchId;
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = order.ClientId;
        command.Parameters.Add("@CanUseActions", SqlDbType.Bit).Value = canUseActions;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("The selected client is no longer available.");
        var tierDiscount = reader.GetDecimal(4);
        var promoDiscount = reader.GetDecimal(8);
        var rewardDiscount = reader.GetDecimal(13);
        var best = Math.Max(tierDiscount, Math.Max(promoDiscount, rewardDiscount));
        var source = best <= 0m ? "None" : tierDiscount >= promoDiscount && tierDiscount >= rewardDiscount ? "Tier" : promoDiscount >= rewardDiscount ? "Promo" : "Loyalty";
        var bestDiscount = Math.Min(order.TotalAmount, best);
        return new CheckoutOffer { LoyaltyPoints = IntegerValue(reader, 0), TierName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2), TierMultiplier = reader.GetDecimal(3), TierDiscount = tierDiscount, PromoId = reader.IsDBNull(5) ? 0 : IntegerValue(reader, 5), PromoCode = reader.IsDBNull(6) ? string.Empty : reader.GetString(6), PromoEligible = reader.GetBoolean(7), PromoDiscount = promoDiscount, RewardId = reader.IsDBNull(9) ? 0 : IntegerValue(reader, 9), RewardCode = reader.IsDBNull(10) ? string.Empty : reader.GetString(10), RewardPoints = reader.IsDBNull(11) ? 0 : IntegerValue(reader, 11), RewardEligible = reader.GetBoolean(12), RewardDiscount = rewardDiscount, PromoRetentionReason = reader.GetString(14), RewardRetentionReason = reader.GetString(15), BestDiscount = bestDiscount, TotalDue = Math.Max(0m, order.TotalAmount - bestDiscount), DiscountSource = source };
    }

    private static bool IsProductionComplete(string productionStatus, string orderStatus)
    {
        var status = string.IsNullOrWhiteSpace(productionStatus) ? orderStatus : productionStatus;
        return string.Equals(status, "Ready for Pickup", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "ReadyForPickup", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<List<RewardOption>> ReadRewards(SqlConnection connection, int clientId, decimal subtotal, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT r.LoyaltyTierId,r.TierCode,r.RequiredPoints,r.DiscountPercent,COALESCE(r.MinimumOrder,0),
CONCAT(r.RequiredPoints,N' pts · ',CONVERT(NVARCHAR(20),r.DiscountPercent),N'%',CASE WHEN r.TierCode LIKE N'%VIP%' THEN N' Loyalty VIP Discount' ELSE N' Loyalty Discount' END) AS RewardLabel
FROM dbo.LoyaltyTiers r INNER JOIN dbo.Clients c ON c.ClientId=@ClientId
 WHERE r.IsActive=1 AND (r.StartDate IS NULL OR r.StartDate<=GETDATE()) AND (r.ExpiryDate IS NULL OR GETDATE()<=r.ExpiryDate) AND r.RequiredPoints<=c.LoyaltyPoints AND COALESCE(r.MinimumOrder,0)<=@Subtotal ORDER BY r.RequiredPoints,r.LoyaltyTierId";
        var result = new List<RewardOption> { new() { LoyaltyTierId = 0, TierCode = "No reward", RewardLabel = "No reward" } };
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
        AddMoney(command, "@Subtotal", subtotal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) result.Add(new RewardOption { LoyaltyTierId = IntegerValue(reader, 0), TierCode = reader.GetString(1), RequiredPoints = IntegerValue(reader, 2), DiscountPercent = reader.GetDecimal(3), MinimumOrder = reader.GetDecimal(4), RewardLabel = reader.GetString(5) });
        return result;
    }

    private static int IntegerValue(SqlDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? 0 : decimal.ToInt32(Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture));
    }

    private static async Task<InvoiceMutationState?> ReadInvoiceForUpdate(SqlConnection connection, SqlTransaction transaction, int id, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT p.PaymentTransactionId,p.InvoiceNumber,p.PrintOrderId,o.TicketNumber,o.BranchId,o.ClientId,
p.Subtotal,p.NetTotal,p.AmountPaid,p.BalanceRemaining,p.PromoId,p.LoyaltyRewardId,p.TierMultiplier,
p.PromoUsageCounted,p.LoyaltyRewardRedeemed,p.IsArchived,p.InvoiceStatus,p.BillingNotes,o.DueDate
FROM dbo.PaymentTransactions p WITH(UPDLOCK,HOLDLOCK) INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId
WHERE p.PaymentTransactionId=@Id AND o.BranchId=@BranchId";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new InvoiceMutationState { PaymentId = reader.GetInt32(0), ReceiptNumber = reader.GetString(1), PrintOrderId = reader.GetInt32(2), TicketNumber = reader.GetString(3), BranchId = reader.GetInt32(4), ClientId = reader.GetInt32(5), Subtotal = reader.GetDecimal(6), NetTotal = reader.GetDecimal(7), AmountPaid = reader.GetDecimal(8), BalanceRemaining = reader.GetDecimal(9), PromoId = reader.IsDBNull(10) ? null : reader.GetInt32(10), RewardId = reader.IsDBNull(11) ? null : reader.GetInt32(11), TierMultiplier = reader.IsDBNull(12) ? 1m : reader.GetDecimal(12), PromoUsageCounted = !reader.IsDBNull(13) && reader.GetBoolean(13), LoyaltyRewardRedeemed = !reader.IsDBNull(14) && reader.GetBoolean(14), IsArchived = !reader.IsDBNull(15) && reader.GetBoolean(15), PaymentStatus = reader.GetString(16), BillingNotes = reader.IsDBNull(17) ? string.Empty : reader.GetString(17), DueDate = reader.IsDBNull(18) ? DateTime.Today : reader.GetDateTime(18) };
    }

    private static async Task<InvoiceRecord> ReadInvoice(SqlDataReader reader)
    {
        return new InvoiceRecord { PaymentId = reader.GetInt32(0), ReceiptNumber = reader.GetString(1), PromoId = reader.IsDBNull(2) ? null : reader.GetInt32(2), PromoCode = reader.IsDBNull(3) ? string.Empty : reader.GetString(3), PrintOrderId = reader.GetInt32(4), TicketNumber = reader.GetString(5), BranchId = reader.GetInt32(6), ClientId = reader.GetInt32(7), ClientName = reader.GetString(8), Subtotal = reader.GetDecimal(9), InvoiceTotal = reader.GetDecimal(10), DiscountApplied = reader.GetDecimal(11), LoyaltyPointsRedeemed = reader.GetInt32(12), AmountPaid = reader.GetDecimal(13), ChangeDue = reader.GetDecimal(14), BalanceRemaining = reader.GetDecimal(15), PaymentMethod = reader.IsDBNull(16) ? string.Empty : reader.GetString(16), IsArchived = !reader.IsDBNull(17) && reader.GetBoolean(17), BillingNotes = reader.IsDBNull(18) ? string.Empty : reader.GetString(18), DueDate = reader.IsDBNull(19) ? DateTime.Today : reader.GetDateTime(19), CreatedAt = reader.GetDateTime(20), PaymentStatus = reader.GetString(21) };
    }

    private static async Task<InvoiceMetrics> ReadMetrics(SqlConnection connection, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT COALESCE(SUM(CASE WHEN CONVERT(date,p.PaidAt)=CONVERT(date,GETDATE()) AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN p.AmountPaid ELSE 0 END),0),
COALESCE(SUM(CASE WHEN YEAR(p.PaidAt)=YEAR(GETDATE()) AND MONTH(p.PaidAt)=MONTH(GETDATE()) AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN p.AmountPaid ELSE 0 END),0),
COALESCE(SUM(CASE WHEN ISNULL(p.IsArchived,0)=0 AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded',N'Partially Refunded') AND p.BalanceRemaining>0 THEN p.BalanceRemaining ELSE 0 END),0),
(SELECT COUNT(1) FROM dbo.PaymentTransactions overdue INNER JOIN dbo.PrintOrders overdueOrder ON overdueOrder.PrintOrderId=overdue.PrintOrderId WHERE overdueOrder.BranchId=@BranchId AND ISNULL(overdue.IsArchived,0)=0 AND ISNULL(overdue.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded',N'Partially Refunded') AND overdue.BalanceRemaining>0 AND overdueOrder.DueDate<CONVERT(date,GETDATE()))
 FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND ISNULL(p.IsArchived,0)=0";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return new InvoiceMetrics();
        return new InvoiceMetrics { TodayPaid = reader.GetDecimal(0), MonthPaid = reader.GetDecimal(1), Outstanding = reader.GetDecimal(2), OverdueCount = reader.GetInt32(3) };
    }

    private static async Task<int> ScalarInt(SqlConnection connection, string sql, CancellationToken cancellationToken, params SqlParameter[] parameters)
    {
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<int> ScalarInt(SqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<int> ScalarInt(SqlConnection connection, SqlTransaction transaction, string sql, CancellationToken cancellationToken, params SqlParameter[] parameters)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(parameters);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<StaffIdentity?> GetStaff(SqlConnection connection, SqlTransaction transaction, int id, CancellationToken cancellationToken)
    {
        var actor = await FrontDeskBranchScope.FromStaffIdAsync(connection, transaction, id, cancellationToken);
        return actor == null ? null : new StaffIdentity(actor.StaffUserId, actor.Username, actor.Role, actor.BranchId);
    }

    private static async Task InsertAudit(SqlConnection connection, SqlTransaction transaction, StaffIdentity staff, string action, string details, CancellationToken cancellationToken, string module = "Invoices & Payments", int? branchId = null)
    {
        await AuditLogger.LogAsync(connection, transaction, null, branchId ?? staff.BranchId, staff.Role, staff.Username, module, action, details, cancellationToken);
    }

    private static async Task SyncOrderPaymentStatus(SqlConnection connection, SqlTransaction transaction, int orderId, CancellationToken cancellationToken)
    {
        const string sql = @"UPDATE dbo.PrintOrders SET PaymentStatus=CASE WHEN
ISNULL((SELECT SUM(CASE WHEN ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN AmountPaid ELSE 0 END) FROM dbo.PaymentTransactions WHERE PrintOrderId=@Id),0)>=
ISNULL((SELECT MAX(CASE WHEN ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN NetTotal END) FROM dbo.PaymentTransactions WHERE PrintOrderId=@Id),TotalAmount) THEN N'Paid'
WHEN ISNULL((SELECT SUM(CASE WHEN ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN AmountPaid ELSE 0 END) FROM dbo.PaymentTransactions WHERE PrintOrderId=@Id),0)>0 THEN N'Partial' ELSE N'Unpaid' END WHERE PrintOrderId=@Id";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = orderId;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private IActionResult DatabaseFailure(Exception exception)
    {
        if (exception is RequestException requestException) return Problem(statusCode: requestException.StatusCode, title: requestException.Title, detail: requestException.Message);
        if (exception is ArgumentException or InvalidOperationException) return Problem(statusCode: 400, title: "Invoices & payments operation failed", detail: exception.Message);
        return Problem(statusCode: 500, title: "Invoices & payments service operation failed", detail: exception.Message);
    }

    private static SqlParameter P(string name, object value) => new(name, value);
    private static void AddMoney(SqlCommand command, string name, decimal value)
    {
        var parameter = command.Parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = 18;
        parameter.Scale = 2;
        parameter.Value = value;
    }
    private sealed record StaffIdentity(int StaffUserId, string Username, string Role, int BranchId);
    private sealed class InvoiceMutationState
    {
        public int PaymentId { get; set; }
        public string ReceiptNumber { get; set; } = string.Empty;
        public int PrintOrderId { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public int ClientId { get; set; }
        public decimal Subtotal { get; set; }
        public decimal NetTotal { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal BalanceRemaining { get; set; }
        public int? PromoId { get; set; }
        public int? RewardId { get; set; }
        public decimal TierMultiplier { get; set; }
        public bool PromoUsageCounted { get; set; }
        public bool LoyaltyRewardRedeemed { get; set; }
        public bool IsArchived { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string BillingNotes { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
    }
    private sealed class RequestException(int statusCode, string title, string message) : Exception(message) { public int StatusCode { get; } = statusCode; public string Title { get; } = title; }
}

public sealed class InvoiceRegisterResponse { public IReadOnlyList<InvoiceRecord> Invoices { get; set; } = Array.Empty<InvoiceRecord>(); public InvoiceMetrics Metrics { get; set; } = new(); public int ArchivedCount { get; set; } }
public sealed class InvoiceRecord { public int PaymentId { get; set; } public string ReceiptNumber { get; set; } = string.Empty; public int? PromoId { get; set; } public string PromoCode { get; set; } = string.Empty; public int PrintOrderId { get; set; } public string TicketNumber { get; set; } = string.Empty; public int BranchId { get; set; } public int ClientId { get; set; } public string ClientName { get; set; } = string.Empty; public decimal Subtotal { get; set; } public decimal InvoiceTotal { get; set; } public decimal DiscountApplied { get; set; } public int LoyaltyPointsRedeemed { get; set; } public decimal AmountPaid { get; set; } public decimal ChangeDue { get; set; } public decimal BalanceRemaining { get; set; } public string PaymentMethod { get; set; } = string.Empty; public bool IsArchived { get; set; } public string BillingNotes { get; set; } = string.Empty; public DateTime DueDate { get; set; } public DateTime CreatedAt { get; set; } public string PaymentStatus { get; set; } = string.Empty; }
public sealed class InvoiceMetrics { public decimal TodayPaid { get; set; } public decimal MonthPaid { get; set; } public decimal Outstanding { get; set; } public int OverdueCount { get; set; } }
public sealed class CheckoutLookupResponse { public IReadOnlyList<CheckoutOrder> Orders { get; set; } = Array.Empty<CheckoutOrder>(); }
    public sealed class CheckoutOrder { public int PrintOrderId { get; set; } public string TicketNumber { get; set; } = string.Empty; public int ClientId { get; set; } public int BranchId { get; set; } public string ClientName { get; set; } = string.Empty; public string ProductCategory { get; set; } = string.Empty; public decimal TotalAmount { get; set; } public int LoyaltyPoints { get; set; } public DateTime? DueDate { get; set; } public string Status { get; set; } = string.Empty; public string ProductionStatus { get; set; } = string.Empty; }
public sealed class OfferResponse { public CheckoutOffer Offer { get; set; } = new(); public IReadOnlyList<RewardOption> Rewards { get; set; } = Array.Empty<RewardOption>(); }
public sealed class CheckoutOffer { public int LoyaltyPoints { get; set; } public string TierName { get; set; } = string.Empty; public decimal TierMultiplier { get; set; } = 1m; public decimal TierDiscount { get; set; } public int PromoId { get; set; } public string PromoCode { get; set; } = string.Empty; public bool PromoEligible { get; set; } public decimal PromoDiscount { get; set; } public int RewardId { get; set; } public string RewardCode { get; set; } = string.Empty; public int RewardPoints { get; set; } public bool RewardEligible { get; set; } public decimal RewardDiscount { get; set; } public string PromoRetentionReason { get; set; } = string.Empty; public string RewardRetentionReason { get; set; } = string.Empty; public decimal BestDiscount { get; set; } public decimal TotalDue { get; set; } public string DiscountSource { get; set; } = "None"; }
public sealed class RewardOption { public int LoyaltyTierId { get; set; } public string TierCode { get; set; } = string.Empty; public int RequiredPoints { get; set; } public decimal DiscountPercent { get; set; } public decimal MinimumOrder { get; set; } public string RewardLabel { get; set; } = string.Empty; }
public sealed class PromoLookupResponse { public IReadOnlyList<PromoOption> Promos { get; set; } = Array.Empty<PromoOption>(); }
public sealed class PromoOption { public int PromoId { get; set; } public string PromoCode { get; set; } = string.Empty; public string DiscountType { get; set; } = string.Empty; public decimal DiscountValue { get; set; } public decimal DiscountPercent { get; set; } public decimal MinimumSpend { get; set; } public string Display { get { var discount = DiscountType is "Fixed" or "Fixed PHP" ? "PHP " + DiscountValue.ToString("N2", CultureInfo.CurrentCulture) : (DiscountValue > 0m ? DiscountValue : DiscountPercent).ToString("0.##", CultureInfo.CurrentCulture) + "%"; return PromoCode + " · " + discount; } } }
public sealed class CreateInvoiceRequest { public int PrintOrderId { get; set; } public DateTime InvoiceDate { get; set; } public DateTime DueDate { get; set; } public string Status { get; set; } = "Unpaid"; public string PromoCode { get; set; } = string.Empty; public int RewardId { get; set; } public int StaffUserId { get; set; } }
public sealed class UpdateInvoiceRequest { public DateTime DueDate { get; set; } public decimal Discount { get; set; } public string Status { get; set; } = string.Empty; public string BillingNotes { get; set; } = string.Empty; public bool IsArchived { get; set; } public int StaffUserId { get; set; } }
public sealed class RecordPaymentRequest { public decimal Amount { get; set; } public string Method { get; set; } = string.Empty; public int StaffUserId { get; set; } }
public sealed class VoidRefundRequest { public string RequestType { get; set; } = string.Empty; public decimal Amount { get; set; } public string Reason { get; set; } = string.Empty; public int StaffUserId { get; set; } }
public sealed class InvoiceMutationResponse { public string InvoiceCode { get; set; } = string.Empty; }
