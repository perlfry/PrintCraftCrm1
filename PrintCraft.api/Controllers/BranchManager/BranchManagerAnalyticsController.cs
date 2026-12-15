using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/analytics")]
public sealed class BranchManagerAnalyticsController : BranchManagerControllerBase
{
    public BranchManagerAnalyticsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetAnalytics([FromQuery] string? range, [FromQuery] string? category, CancellationToken cancellationToken)
    {
        try
        {
            var period = string.IsNullOrWhiteSpace(range) ? "This Week" : range.Trim();
            if (period != "Today" && period != "This Week" && period != "This Month" && period != "This Year")
                return BadRequest(new { error = "Choose Today, This Week, This Month, or This Year." });
            var selectedCategory = string.IsNullOrWhiteSpace(category) ? "All Products" : category.Trim();
            if (selectedCategory.Length > 80) return BadRequest(new { error = "Product category is too long." });

            GetPeriod(period, out var from, out var to, out var previousFrom, out var previousTo);
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(manager.Connection, manager.BranchId, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Branch analytics require a Growth or Enterprise subscription." });
            var response = new BranchAnalyticsResponse { BranchName = manager.BranchName };

            const string summarySql = @"SELECT
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category)),0),
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category)),0),
(SELECT COUNT(DISTINCT o.PrintOrderId) FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To AND (@Category=N'All Products' OR o.ProductCategory=@Category)),
(SELECT COUNT(DISTINCT o.PrintOrderId) FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@PreviousFrom AND o.ProductionCompletedAt<@PreviousTo AND (@Category=N'All Products' OR o.ProductCategory=@Category)),
(SELECT COUNT(DISTINCT p.PrintOrderId) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category)),
(SELECT COUNT(DISTINCT p.PrintOrderId) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category));";
            await using (var command = new SqlCommand(summarySql, manager.Connection))
            {
                AddAnalyticsParameters(command, manager.BranchId, from, to, selectedCategory);
                Add(command, "@PreviousFrom", SqlDbType.DateTime2, previousFrom);
                Add(command, "@PreviousTo", SqlDbType.DateTime2, previousTo);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    response.TotalRevenue = Decimal(reader, 0);
                    response.PreviousRevenue = Decimal(reader, 1);
                    response.TotalOrderCount = Integer(reader, 2);
                    response.PreviousOrderCount = Integer(reader, 3);
                    var paidTickets = Integer(reader, 4);
                    var previousPaidTickets = Integer(reader, 5);
                    response.AverageOrderValue = paidTickets == 0 ? 0m : response.TotalRevenue / paidTickets;
                    response.PreviousAverageOrderValue = previousPaidTickets == 0 ? 0m : response.PreviousRevenue / previousPaidTickets;
                    var elapsedTo = to > DateTime.Today.AddDays(1) ? DateTime.Today.AddDays(1) : to;
                    response.AverageDailyOrders = response.TotalOrderCount / (decimal)Math.Max(1, Math.Ceiling((elapsedTo - from).TotalDays));
                }
            }

            const string salesSql = @"SELECT CASE WHEN DATEDIFF(day,@From,@To)>31 THEN CONVERT(NVARCHAR(7),CONVERT(date,p.PaidAt),120) ELSE CONVERT(NVARCHAR(10),CONVERT(date,p.PaidAt),23) END,SUM(p.AmountPaid),COUNT(DISTINCT p.PrintOrderId)
FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId
WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category)
GROUP BY CASE WHEN DATEDIFF(day,@From,@To)>31 THEN CONVERT(NVARCHAR(7),CONVERT(date,p.PaidAt),120) ELSE CONVERT(NVARCHAR(10),CONVERT(date,p.PaidAt),23) END ORDER BY 1;";
            await using (var command = new SqlCommand(salesSql, manager.Connection))
            {
                AddAnalyticsParameters(command, manager.BranchId, from, to, selectedCategory);
                response.SalesTrend = await ReadListAsync(command, reader => new BranchMetricPoint { Label = Text(reader, 0), Value = Decimal(reader, 1), OrderCount = Integer(reader, 2) }, cancellationToken);
            }
            const string salesPreviousSql = @"SELECT ISNULL(SUM(p.AmountPaid),0) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId
WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category);";
            response.SalesPreviousTotal = await ReadScalarDecimalAsync(manager.Connection, salesPreviousSql, manager.BranchId, previousFrom, previousTo, selectedCategory, cancellationToken);

            const string salesDetailsSql = @"SELECT TOP (250) ISNULL(p.InvoiceNumber,N''),ISNULL(o.TicketNumber,N''),LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))),CONCAT(ISNULL(o.ProductCategory,N''),N' · ',ISNULL(p.InvoiceStatus,N'')),p.AmountPaid,p.PaidAt
FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId LEFT JOIN dbo.Clients c ON c.ClientId=o.ClientId
WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND (@Category=N'All Products' OR o.ProductCategory=@Category) ORDER BY p.PaidAt DESC,p.PaymentTransactionId DESC;";
            response.SalesTransactions = await ReadDetailsAsync(manager.Connection, salesDetailsSql, manager.BranchId, from, to, selectedCategory, cancellationToken);

            const string mixSql = @"SELECT ISNULL(o.ProductCategory,N'Uncategorized'),COUNT(DISTINCT o.PrintOrderId) AS Orders
FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To AND (@Category=N'All Products' OR o.ProductCategory=@Category)
GROUP BY o.ProductCategory ORDER BY Orders DESC,o.ProductCategory;";
            await using (var command = new SqlCommand(mixSql, manager.Connection))
            {
                AddAnalyticsParameters(command, manager.BranchId, from, to, selectedCategory);
                response.ProductMix = await ReadListAsync(command, reader => new BranchMetricPoint { Label = Text(reader, 0), Value = Decimal(reader, 1) }, cancellationToken);
            }
            const string mixPreviousSql = @"SELECT COUNT(DISTINCT o.PrintOrderId) FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To AND (@Category=N'All Products' OR o.ProductCategory=@Category);";
            response.ProductPreviousTotal = await ReadScalarDecimalAsync(manager.Connection, mixPreviousSql, manager.BranchId, previousFrom, previousTo, selectedCategory, cancellationToken);

            const string productDetailsSql = @"SELECT TOP (250) ISNULL(o.TicketNumber,N''),LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))),ISNULL(NULLIF(LTRIM(RTRIM(o.ProductCategory)),N''),N'Uncategorized'),CONCAT(CASE WHEN o.Status=N'Completed' THEN N'Completed order' ELSE CONCAT(N'Paid order · ',o.Status) END,N' · quantity ',o.Quantity),ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0),COALESCE((SELECT MAX(p.PaidAt) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),o.ProductionCompletedAt,o.CreatedAt)
FROM dbo.PrintOrders o LEFT JOIN dbo.Clients c ON c.ClientId=o.ClientId
WHERE o.BranchId=@BranchId AND (@Category=N'All Products' OR o.ProductCategory=@Category) AND ((o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To) OR EXISTS(SELECT 1 FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded'))) ORDER BY COALESCE((SELECT MAX(p.PaidAt) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),o.ProductionCompletedAt,o.CreatedAt) DESC,o.PrintOrderId DESC;";
            response.ProductTransactions = await ReadDetailsAsync(manager.Connection, productDetailsSql, manager.BranchId, from, to, selectedCategory, cancellationToken);

            const string categoriesSql = @"WITH CategorizedOrders AS
(
    SELECT ISNULL(NULLIF(LTRIM(RTRIM(o.ProductCategory)),N''),N'Uncategorized') AS Category,o.Status,o.ProductionCompletedAt,o.PrintOrderId,ISNULL(currentPayments.Revenue,0) AS Revenue,ISNULL(previousPayments.Revenue,0) AS PreviousRevenue
    FROM dbo.PrintOrders o
    OUTER APPLY(SELECT SUM(p.AmountPaid) AS Revenue FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')) currentPayments
    OUTER APPLY(SELECT SUM(p.AmountPaid) AS Revenue FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')) previousPayments
    WHERE o.BranchId=@BranchId AND
        (EXISTS(SELECT 1 FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded'))
         OR EXISTS(SELECT 1 FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded'))
         OR (o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To)
         OR (o.Status=N'Completed' AND o.ProductionCompletedAt>=@PreviousFrom AND o.ProductionCompletedAt<@PreviousTo))
), CategoryTotals AS
(
    SELECT Category,COUNT(DISTINCT CASE WHEN Status=N'Completed' AND ProductionCompletedAt>=@From AND ProductionCompletedAt<@To THEN PrintOrderId END) AS Orders,SUM(Revenue) AS Revenue,SUM(PreviousRevenue) AS PreviousRevenue
    FROM CategorizedOrders GROUP BY Category
)
SELECT Category,Orders,Revenue,CASE WHEN (SELECT SUM(Revenue) FROM CategoryTotals)=0 THEN 0 ELSE 100.0*Revenue/(SELECT SUM(Revenue) FROM CategoryTotals) END,PreviousRevenue
FROM CategoryTotals WHERE @Category=N'All Products' OR Category=@Category ORDER BY Revenue DESC,Orders DESC,Category;";
            await using (var command = new SqlCommand(categoriesSql, manager.Connection))
            {
                AddAnalyticsParameters(command, manager.BranchId, from, to, selectedCategory);
                Add(command, "@PreviousFrom", SqlDbType.DateTime2, previousFrom);
                Add(command, "@PreviousTo", SqlDbType.DateTime2, previousTo);
                response.CategoryMetrics = await ReadListAsync(command, reader => new BranchAnalyticsCategory { Category = Text(reader, 0), OrderCount = Integer(reader, 1), Revenue = Decimal(reader, 2), SharePercent = Decimal(reader, 3), PreviousRevenue = Decimal(reader, 4) }, cancellationToken);
            }
            const string categoryListSql = @"SELECT DISTINCT LTRIM(RTRIM(ProductCategory)) FROM dbo.PrintOrders WHERE BranchId=@BranchId AND NULLIF(LTRIM(RTRIM(ProductCategory)),N'') IS NOT NULL ORDER BY 1;";
            await using (var command = new SqlCommand(categoryListSql, manager.Connection))
            {
                Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                response.AvailableCategories = await ReadListAsync(command, reader => Text(reader, 0), cancellationToken);
            }
            var topCategory = response.CategoryMetrics.OrderByDescending(item => item.Revenue).FirstOrDefault();
            if (topCategory != null) { response.TopCategory = topCategory.Category; response.TopCategoryShare = topCategory.SharePercent; }
            response.ProductRevenueCurrentTotal = response.CategoryMetrics.Sum(item => item.Revenue);
            response.ProductRevenuePreviousTotal = response.CategoryMetrics.Sum(item => item.PreviousRevenue);

            const string staffSql = @"SELECT TOP (8) LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))),COUNT(DISTINCT o.PrintOrderId) AS Orders
FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username INNER JOIN dbo.PrintOrders o ON o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To AND (o.AssignedStaffId=u.UserId OR o.ProductionStaffUserId=s.StaffUserId OR o.CreatedByStaffUserId=s.StaffUserId)
WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND (@Category=N'All Products' OR o.ProductCategory=@Category)
GROUP BY s.StaffUserId,s.FirstName,s.MiddleName,s.LastName ORDER BY Orders DESC,s.FirstName,s.LastName;";
            await using (var command = new SqlCommand(staffSql, manager.Connection))
            {
                AddAnalyticsParameters(command, manager.BranchId, from, to, selectedCategory);
                response.StaffThroughput = await ReadListAsync(command, reader => new BranchMetricPoint { Label = Text(reader, 0), Value = Decimal(reader, 1) }, cancellationToken);
            }
            const string staffPreviousSql = @"SELECT COUNT(*) FROM (SELECT s.StaffUserId,o.PrintOrderId FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username INNER JOIN dbo.PrintOrders o ON o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To AND (o.AssignedStaffId=u.UserId OR o.ProductionStaffUserId=s.StaffUserId OR o.CreatedByStaffUserId=s.StaffUserId) WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND (@Category=N'All Products' OR o.ProductCategory=@Category) GROUP BY s.StaffUserId,o.PrintOrderId) assignments;";
            response.StaffCurrentTotal = await ReadScalarDecimalAsync(manager.Connection, staffPreviousSql, manager.BranchId, from, to, selectedCategory, cancellationToken);
            response.StaffPreviousTotal = await ReadScalarDecimalAsync(manager.Connection, staffPreviousSql, manager.BranchId, previousFrom, previousTo, selectedCategory, cancellationToken);

            const string staffMetricsSql = @"WITH StaffOrders AS
(
    SELECT s.StaffUserId,LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))) AS StaffName,o.PrintOrderId,o.Status,o.CreatedAt,o.ProductionCompletedAt,o.ProductCategory,
        ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0) AS PaidRevenue
    FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username
    LEFT JOIN dbo.PrintOrders o ON o.BranchId=@BranchId AND (o.AssignedStaffId=u.UserId OR o.ProductionStaffUserId=s.StaffUserId OR o.CreatedByStaffUserId=s.StaffUserId)
        AND ((o.CreatedAt>=@From AND o.CreatedAt<@To) OR (o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To))
    WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND (@Category=N'All Products' OR o.ProductCategory=@Category)
)
SELECT StaffName,
COUNT(DISTINCT CASE WHEN CreatedAt>=@From AND CreatedAt<@To THEN PrintOrderId END),
COUNT(DISTINCT CASE WHEN Status=N'Completed' AND ProductionCompletedAt>=@From AND ProductionCompletedAt<@To THEN PrintOrderId END),
ISNULL(SUM(PaidRevenue),0),
CASE WHEN MAX(totals.BranchCompleted)=0 THEN 0 ELSE 100.0*COUNT(DISTINCT CASE WHEN Status=N'Completed' AND ProductionCompletedAt>=@From AND ProductionCompletedAt<@To THEN PrintOrderId END)/MAX(totals.BranchCompleted) END
FROM StaffOrders
CROSS JOIN (SELECT COUNT(DISTINCT PrintOrderId) AS BranchCompleted FROM dbo.PrintOrders WHERE BranchId=@BranchId AND Status=N'Completed' AND ProductionCompletedAt>=@From AND ProductionCompletedAt<@To AND (@Category=N'All Products' OR ProductCategory=@Category)) totals
GROUP BY StaffUserId,StaffName HAVING COUNT(DISTINCT CASE WHEN CreatedAt>=@From AND CreatedAt<@To THEN PrintOrderId END)>0 OR COUNT(DISTINCT CASE WHEN Status=N'Completed' AND ProductionCompletedAt>=@From AND ProductionCompletedAt<@To THEN PrintOrderId END)>0
ORDER BY 3 DESC,1;";
            await using (var command = new SqlCommand(staffMetricsSql, manager.Connection))
            {
                AddAnalyticsParameters(command, manager.BranchId, from, to, selectedCategory);
                response.StaffMetrics = await ReadListAsync(command, reader => new BranchAnalyticsStaff { StaffName = Text(reader, 0), HandledOrders = Integer(reader, 1), CompletedOrders = Integer(reader, 2), Revenue = Decimal(reader, 3), EfficiencyShare = Decimal(reader, 4) }, cancellationToken);
            }

            const string staffDetailsSql = @"SELECT TOP (250) ISNULL(o.TicketNumber,N''),LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))),ISNULL(NULLIF(LTRIM(RTRIM(o.ProductCategory)),N''),N'Uncategorized'),CASE WHEN o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To THEN N'Completed ticket' ELSE CONCAT(N'Handled order · ',o.Status) END,
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0),
CASE WHEN o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To THEN o.ProductionCompletedAt ELSE o.CreatedAt END
FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username INNER JOIN dbo.PrintOrders o ON o.BranchId=@BranchId AND (o.AssignedStaffId=u.UserId OR o.ProductionStaffUserId=s.StaffUserId OR o.CreatedByStaffUserId=s.StaffUserId)
WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND (@Category=N'All Products' OR o.ProductCategory=@Category)
AND ((o.CreatedAt>=@From AND o.CreatedAt<@To) OR (o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To)) ORDER BY 6 DESC,o.PrintOrderId DESC;";
            response.StaffTransactions = await ReadDetailsAsync(manager.Connection, staffDetailsSql, manager.BranchId, from, to, selectedCategory, cancellationToken);
            return Ok(response);
        }
        catch (Exception exception) { return ServiceError(exception, "Branch analytics service operation failed"); }
    }

    private static void GetPeriod(string period, out DateTime from, out DateTime to, out DateTime previousFrom, out DateTime previousTo)
    {
        var today = DateTime.Today;
        if (period == "Today") { from = today; to = from.AddDays(1); previousFrom = from.AddDays(-1); previousTo = from; }
        else if (period == "This Month") { from = new DateTime(today.Year, today.Month, 1); to = from.AddMonths(1); previousFrom = from.AddMonths(-1); previousTo = from; }
        else if (period == "This Year") { from = new DateTime(today.Year, 1, 1); to = from.AddYears(1); previousFrom = from.AddYears(-1); previousTo = from; }
        else { from = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)); to = from.AddDays(7); previousFrom = from.AddDays(-7); previousTo = from; }
    }

    private static void AddAnalyticsParameters(SqlCommand command, int branchId, DateTime from, DateTime to, string category)
    {
        Add(command, "@BranchId", SqlDbType.Int, branchId);
        Add(command, "@From", SqlDbType.DateTime2, from);
        Add(command, "@To", SqlDbType.DateTime2, to);
        Add(command, "@Category", SqlDbType.NVarChar, category, 80);
    }

    private static async Task<decimal> ReadScalarDecimalAsync(SqlConnection connection, string sql, int branchId, DateTime from, DateTime to, string category, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        AddAnalyticsParameters(command, branchId, from, to, category);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task<List<BranchAnalyticsDetail>> ReadDetailsAsync(SqlConnection connection, string sql, int branchId, DateTime from, DateTime to, string category, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        AddAnalyticsParameters(command, branchId, from, to, category);
        return await ReadListAsync(command, reader => new BranchAnalyticsDetail
        {
            Reference = Text(reader, 0), Counterparty = Text(reader, 1), Label = Text(reader, 2), Detail = Text(reader, 3), Value = Decimal(reader, 4), Timestamp = NullableDate(reader, 5)
        }, cancellationToken);
    }
}

public sealed class BranchAnalyticsResponse
{
    public string BranchName { get; set; } = string.Empty;
    public decimal TotalRevenue { get; set; }
    public decimal PreviousRevenue { get; set; }
    public decimal TotalOrderCount { get; set; }
    public decimal PreviousOrderCount { get; set; }
    public decimal AverageDailyOrders { get; set; }
    public decimal AverageOrderValue { get; set; }
    public decimal PreviousAverageOrderValue { get; set; }
    public string TopCategory { get; set; } = string.Empty;
    public decimal TopCategoryShare { get; set; }
    public List<string> AvailableCategories { get; set; } = new();
    public List<BranchAnalyticsCategory> CategoryMetrics { get; set; } = new();
    public List<BranchAnalyticsStaff> StaffMetrics { get; set; } = new();
    public decimal ProductRevenueCurrentTotal { get; set; }
    public decimal ProductRevenuePreviousTotal { get; set; }
    public List<BranchMetricPoint> SalesTrend { get; set; } = new();
    public List<BranchMetricPoint> ProductMix { get; set; } = new();
    public List<BranchMetricPoint> StaffThroughput { get; set; } = new();
    public decimal SalesPreviousTotal { get; set; }
    public decimal ProductPreviousTotal { get; set; }
    public decimal StaffCurrentTotal { get; set; }
    public decimal StaffPreviousTotal { get; set; }
    public List<BranchAnalyticsDetail> SalesTransactions { get; set; } = new();
    public List<BranchAnalyticsDetail> ProductTransactions { get; set; } = new();
    public List<BranchAnalyticsDetail> StaffTransactions { get; set; } = new();
}

public sealed class BranchMetricPoint { public string Label { get; set; } = string.Empty; public decimal Value { get; set; } public int OrderCount { get; set; } }
public sealed class BranchAnalyticsCategory { public string Category { get; set; } = string.Empty; public int OrderCount { get; set; } public decimal Revenue { get; set; } public decimal SharePercent { get; set; } public decimal PreviousRevenue { get; set; } }
public sealed class BranchAnalyticsStaff { public string StaffName { get; set; } = string.Empty; public int HandledOrders { get; set; } public int CompletedOrders { get; set; } public decimal Revenue { get; set; } public decimal EfficiencyShare { get; set; } }
public sealed class BranchAnalyticsDetail { public string Reference { get; set; } = string.Empty; public string Counterparty { get; set; } = string.Empty; public string Label { get; set; } = string.Empty; public string Detail { get; set; } = string.Empty; public decimal Value { get; set; } public DateTime? Timestamp { get; set; } }
