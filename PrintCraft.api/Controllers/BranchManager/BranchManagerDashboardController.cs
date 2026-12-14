using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/dashboard")]
public sealed class BranchManagerDashboardController : BranchManagerControllerBase
{
    public BranchManagerDashboardController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetDashboard([FromQuery] DateTime? date, [FromQuery] string? period, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            var data = new BranchDashboardResponse { BranchName = manager.BranchName };
            var selected = (date ?? DateTime.Today).Date;
            var hasCustomRange = fromDate.HasValue || toDate.HasValue;
            var selectedPeriod = string.IsNullOrWhiteSpace(period) ? "This Week" : period.Trim();
            DateTime periodFrom, periodTo;
            if (hasCustomRange)
            {
                if (!fromDate.HasValue || !toDate.HasValue || toDate.Value.Date < fromDate.Value.Date || toDate.Value.Date == DateTime.MaxValue.Date)
                    return BadRequest(new { error = "Choose a valid start and end date." });
                periodFrom = fromDate.Value.Date;
                periodTo = toDate.Value.Date.AddDays(1);
                selectedPeriod = "Date Range";
                data.RevenueTarget = 20000m * (decimal)(periodTo - periodFrom).TotalDays;
                data.PeriodLabel = periodFrom.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) + " – " + toDate.Value.Date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            }
            else
            {
                if (selectedPeriod == "Today") { periodFrom = selected; periodTo = selected.AddDays(1); data.RevenueTarget = 20000m; }
                else if (selectedPeriod == "This Week") { periodFrom = selected.AddDays(-(((int)selected.DayOfWeek + 6) % 7)); periodTo = periodFrom.AddDays(7); data.RevenueTarget = 140000m; }
                else if (selectedPeriod == "This Month") { periodFrom = new DateTime(selected.Year, selected.Month, 1); periodTo = periodFrom.AddMonths(1); data.RevenueTarget = 560000m; }
                else if (selectedPeriod == "This Year") { periodFrom = new DateTime(selected.Year, 1, 1); periodTo = periodFrom.AddYears(1); data.RevenueTarget = 6720000m; }
                else if (selectedPeriod == "All Time") { periodFrom = new DateTime(1753, 1, 1); periodTo = selected.AddDays(1); data.RevenueTarget = 0m; }
                else return BadRequest(new { error = "Choose Today, This Week, This Month, This Year, or All Time." });
                data.PeriodLabel = selectedPeriod;
            }
            const string periodSql = @"SELECT
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0),
(SELECT COUNT(1) FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To AND (o.Status=N'Completed' OR o.ProductionStatus IN(N'Ready for Pickup',N'Completed',N'Delivered')));";
            await using (var command = new SqlCommand(periodSql, manager.Connection))
            {
                Add(command, "@BranchId", System.Data.SqlDbType.Int, manager.BranchId); Add(command, "@From", System.Data.SqlDbType.DateTime2, periodFrom); Add(command, "@To", System.Data.SqlDbType.DateTime2, periodTo);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken)) { data.PeriodRevenue = Decimal(reader, 0); data.CompletedOrders = Integer(reader, 1); }
            }
            const string countsSql = @"SELECT
(SELECT COUNT(1) FROM dbo.Users u WHERE u.BranchId=@BranchId AND u.IsActive=1 AND u.Role IN (N'Front Desk',N'FrontDesk',N'Production')) AS ActiveStaff,
(SELECT COUNT(1) FROM dbo.Materials m WHERE m.BranchId=@BranchId AND m.IsActive=1 AND COALESCE(m.CurrentStock,m.QuantityOnHand)<=m.ReorderLevel) AS LowStockAlerts,
(SELECT COUNT(1) FROM dbo.VoidRefundRequests r WHERE r.BranchId=@BranchId AND r.Status=N'Pending' AND r.CreatedAt>=@From AND r.CreatedAt<@To) AS PendingOverrides,
(SELECT COUNT(1) FROM dbo.FeedbackComplaints f WHERE f.BranchId=@BranchId AND f.IsArchived=0 AND f.Type=N'Complaint' AND f.ResolutionStatus<>N'Resolved') AS OpenComplaints,
CAST(CASE WHEN COUNT(1)=0 THEN 0 ELSE 100.0*SUM(CASE WHEN DueDate IS NULL OR ProductionCompletedAt<=DueDate THEN 1 ELSE 0 END)/COUNT(1) END AS DECIMAL(5,1)) AS OnTimeRate
FROM dbo.PrintOrders WHERE BranchId=@BranchId AND ProductionCompletedAt IS NOT NULL;";
            await using (var command = new SqlCommand(countsSql, manager.Connection))
            {
                Add(command, "@BranchId", System.Data.SqlDbType.Int, manager.BranchId); Add(command, "@From", System.Data.SqlDbType.DateTime2, periodFrom); Add(command, "@To", System.Data.SqlDbType.DateTime2, periodTo);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    data.ActiveStaff = Integer(reader, 0); data.LowStockAlerts = Integer(reader, 1); data.PendingOverrides = Integer(reader, 2); data.OpenComplaints = Integer(reader, 3); data.OnTimeRate = Decimal(reader, 4);
                }
            }
            DateTime trendStart, trendEnd;
            int trendBuckets;
            string bucketUnit;
            string bucketLabel;
            if (hasCustomRange)
            {
                var rangeDays = (int)(periodTo - periodFrom).TotalDays;
                trendEnd = periodTo;
                if (rangeDays <= 31)
                {
                    trendStart = periodFrom; trendBuckets = rangeDays; bucketUnit = "day"; bucketLabel = "CONVERT(NVARCHAR(2),DAY(b.BucketStart))";
                }
                else if (rangeDays <= 180)
                {
                    trendStart = periodFrom; trendBuckets = (rangeDays + 6) / 7; bucketUnit = "week"; bucketLabel = "N'Week of '+CONVERT(NVARCHAR(11),b.BucketStart,106)";
                }
                else
                {
                    trendStart = new DateTime(periodFrom.Year, periodFrom.Month, 1);
                    var lastDate = periodTo.AddDays(-1);
                    trendBuckets = (lastDate.Year - trendStart.Year) * 12 + lastDate.Month - trendStart.Month + 1;
                    bucketUnit = "month"; bucketLabel = "LEFT(DATENAME(month,b.BucketStart),3)+N' '+CONVERT(NVARCHAR(4),YEAR(b.BucketStart))";
                }
            }
            else if (selectedPeriod == "Today") { trendStart = selected; trendEnd = selected.AddDays(1); trendBuckets = 1; bucketUnit = "day"; bucketLabel = "N'Today'"; }
            else if (selectedPeriod == "This Week") { trendStart = selected.AddDays(-(((int)selected.DayOfWeek + 6) % 7)); trendEnd = trendStart.AddDays(7); trendBuckets = 7; bucketUnit = "day"; bucketLabel = "LEFT(DATENAME(weekday,b.BucketStart),3)"; }
            else if (selectedPeriod == "This Month") { trendStart = new DateTime(selected.Year, selected.Month, 1); trendEnd = trendStart.AddMonths(1); trendBuckets = DateTime.DaysInMonth(selected.Year, selected.Month); bucketUnit = "day"; bucketLabel = "CONVERT(NVARCHAR(2),DAY(b.BucketStart))"; }
            else if (selectedPeriod == "This Year") { trendStart = new DateTime(selected.Year, 1, 1); trendEnd = trendStart.AddYears(1); trendBuckets = 12; bucketUnit = "month"; bucketLabel = "LEFT(DATENAME(month,b.BucketStart),3)+N' '+CONVERT(NVARCHAR(4),YEAR(b.BucketStart))"; }
            else { trendStart = new DateTime(selected.Year, selected.Month, 1).AddMonths(-11); trendEnd = new DateTime(selected.Year, selected.Month, 1).AddMonths(1); trendBuckets = 12; bucketUnit = "month"; bucketLabel = "LEFT(DATENAME(month,b.BucketStart),3)+N' '+CONVERT(NVARCHAR(4),YEAR(b.BucketStart))"; }
            var bucketEnd = "DATEADD(" + bucketUnit + ",1,b.BucketStart)";
            var previousBucketStart = "DATEADD(" + bucketUnit + ",-@BucketCount,b.BucketStart)";
            var previousBucketEnd = "DATEADD(" + bucketUnit + ",-@BucketCount," + bucketEnd + ")";
            var salesSql = "WITH Buckets AS (SELECT 0 AS BucketOffset UNION ALL SELECT BucketOffset+1 FROM Buckets WHERE BucketOffset<@BucketCount-1) " +
                "SELECT " + bucketLabel + " AS DayLabel, " +
                "COALESCE(SUM(CASE WHEN p.PaidAt>=b.BucketStart AND p.PaidAt<" + bucketEnd + " THEN p.AmountPaid ELSE 0 END),0) AS Revenue, " +
                "COALESCE(SUM(CASE WHEN p.PaidAt>=" + previousBucketStart + " AND p.PaidAt<" + previousBucketEnd + " THEN p.AmountPaid ELSE 0 END),0) AS PreviousRevenue, " +
                "COUNT(DISTINCT CASE WHEN p.PaidAt>=b.BucketStart AND p.PaidAt<" + bucketEnd + " THEN p.PrintOrderId END) AS OrderCount, b.BucketStart AS SalesDate " +
                "FROM Buckets d CROSS APPLY(SELECT DATEADD(" + bucketUnit + ",d.BucketOffset,@TrendStart) AS BucketStart) b " +
                "LEFT JOIN dbo.PrintOrders o ON o.BranchId=@BranchId " +
                "LEFT JOIN dbo.PaymentTransactions p ON p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=DATEADD(" + bucketUnit + ",-@BucketCount,@TrendStart) AND p.PaidAt<@TrendEnd AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') " +
                "GROUP BY b.BucketStart ORDER BY b.BucketStart OPTION(MAXRECURSION 0);";
            await using (var command = new SqlCommand(salesSql, manager.Connection))
            {
                Add(command, "@BranchId", System.Data.SqlDbType.Int, manager.BranchId); Add(command, "@TrendStart", System.Data.SqlDbType.DateTime2, trendStart); Add(command, "@TrendEnd", System.Data.SqlDbType.DateTime2, trendEnd); Add(command, "@BucketCount", System.Data.SqlDbType.Int, trendBuckets);
                data.SalesTrend = await ReadListAsync(command, reader => new BranchSalesDay { DayLabel = Text(reader, 0), Revenue = Decimal(reader, 1), PreviousRevenue = Decimal(reader, 2), OrderCount = Integer(reader, 3), SalesDate = reader.GetDateTime(4) }, cancellationToken);
            }
            var productBucket = bucketUnit == "month" ? "DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1)" : bucketUnit == "week" ? "DATEADD(day,(DATEDIFF(day,@From,p.PaidAt)/7)*7,@From)" : "CONVERT(date,p.PaidAt)";
            var productFrom = selectedPeriod == "All Time" ? trendStart : periodFrom;
            var productTo = selectedPeriod == "All Time" ? trendEnd : periodTo;
            var productSql = "SELECT " + productBucket + ",ISNULL(o.ProductCategory,N'Uncategorized'),SUM(p.AmountPaid),COUNT(DISTINCT p.PrintOrderId) " +
                "FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId " +
                "WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') " +
                "GROUP BY " + productBucket + ",o.ProductCategory ORDER BY " + productBucket + ",SUM(p.AmountPaid) DESC;";
            await using (var command = new SqlCommand(productSql, manager.Connection))
            {
                Add(command, "@BranchId", System.Data.SqlDbType.Int, manager.BranchId); Add(command, "@From", System.Data.SqlDbType.DateTime2, productFrom); Add(command, "@To", System.Data.SqlDbType.DateTime2, productTo);
                var products = await ReadListAsync(command, reader => new BranchProductBreakdown { Category = Text(reader, 1), Revenue = Decimal(reader, 2), OrderCount = Integer(reader, 3), SalesDate = reader.GetDateTime(0) }, cancellationToken);
                foreach (var day in data.SalesTrend) day.TopProducts = products.FindAll(item => item.SalesDate.Date == day.SalesDate.Date);
            }
            const string requestsSql = @"SELECT TOP (8) r.RequestId AS OverrideRequestId,N'OV-'+RIGHT(N'000'+CONVERT(NVARCHAR(10),r.RequestId),3) AS RequestCode,r.TicketNumber,r.InvoiceCode AS InvoiceNumber,r.Amount,r.RequestedBy,r.RequestType,r.Reason,r.CreatedAt AS RequestedAt,r.Status,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName
FROM dbo.VoidRefundRequests r LEFT JOIN dbo.PaymentTransactions p ON p.InvoiceNumber=r.InvoiceCode LEFT JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId AND o.BranchId=r.BranchId LEFT JOIN dbo.Clients c ON c.ClientId=o.ClientId
WHERE r.BranchId=@BranchId AND r.Status=N'Pending' AND r.CreatedAt>=@From AND r.CreatedAt<@To ORDER BY r.CreatedAt;";
            await using (var command = new SqlCommand(requestsSql, manager.Connection))
            {
                Add(command, "@BranchId", System.Data.SqlDbType.Int, manager.BranchId); Add(command, "@From", System.Data.SqlDbType.DateTime2, periodFrom); Add(command, "@To", System.Data.SqlDbType.DateTime2, periodTo);
                data.PendingRequests = await ReadListAsync(command, reader => new BranchApprovalRecord { OverrideRequestId = Integer(reader, 0), RequestCode = Text(reader, 1), TicketNumber = Text(reader, 2), InvoiceNumber = Text(reader, 3), Amount = Decimal(reader, 4), RequestedBy = Text(reader, 5), RequestType = Text(reader, 6), Reason = Text(reader, 7), RequestedAt = NullableDate(reader, 8), Status = Text(reader, 9), ClientName = Text(reader, 10) }, cancellationToken);
            }
            return Ok(data);
        }
        catch (Exception exception) { return ServiceError(exception, "Branch dashboard service operation failed"); }
    }
}

public sealed class BranchDashboardResponse
{
    public string BranchName { get; set; } = string.Empty;
    public string PeriodLabel { get; set; } = string.Empty;
    public decimal PeriodRevenue { get; set; }
    public decimal RevenueTarget { get; set; }
    public int CompletedOrders { get; set; }
    public decimal OnTimeRate { get; set; }
    public int LowStockAlerts { get; set; }
    public int PendingOverrides { get; set; }
    public int OpenComplaints { get; set; }
    public int ActiveStaff { get; set; }
    public List<BranchSalesDay> SalesTrend { get; set; } = new();
    public List<BranchApprovalRecord> PendingRequests { get; set; } = new();
}
public sealed class BranchSalesDay { public string DayLabel { get; set; } = string.Empty; public decimal Revenue { get; set; } public decimal PreviousRevenue { get; set; } public int OrderCount { get; set; } public DateTime SalesDate { get; set; } public List<BranchProductBreakdown> TopProducts { get; set; } = new(); }
public sealed class BranchProductBreakdown { public string Category { get; set; } = string.Empty; public decimal Revenue { get; set; } public int OrderCount { get; set; } public DateTime SalesDate { get; set; } }
public sealed class BranchApprovalRecord { public int OverrideRequestId { get; set; } public string RequestCode { get; set; } = string.Empty; public string TicketNumber { get; set; } = string.Empty; public string InvoiceNumber { get; set; } = string.Empty; public decimal Amount { get; set; } public string RequestedBy { get; set; } = string.Empty; public string RequestType { get; set; } = string.Empty; public string Reason { get; set; } = string.Empty; public string ClientName { get; set; } = string.Empty; public DateTime? RequestedAt { get; set; } public string Status { get; set; } = string.Empty; public string PaymentMethod { get; set; } = string.Empty; }
