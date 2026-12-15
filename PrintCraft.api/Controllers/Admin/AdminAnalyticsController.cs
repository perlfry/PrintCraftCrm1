using Microsoft.AspNetCore.Mvc;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/analytics")]
public sealed class AdminAnalyticsController : AdminControllerBase
{
    public AdminAnalyticsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetAnalytics([FromQuery] int adminUserId, [FromQuery] string? branchName, [FromQuery] DateTime fromDate, [FromQuery] DateTime toDate, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            var canUseBusinessIntelligence = await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(actor.Connection, null, null, cancellationToken);
            var from = canUseBusinessIntelligence ? fromDate.Date : DateTime.Today.AddMonths(-1);
            var effectiveToDate = canUseBusinessIntelligence ? toDate.Date : DateTime.Today;
            if (effectiveToDate < from) return BadRequest(new { error = "The end date must be on or after the start date." });

            var to = effectiveToDate.AddDays(1);
            var previousFrom = from.AddDays(-Math.Max(1, (to - from).Days));
            var previousTo = from;
            var selectedBranch = branchName ?? string.Empty;
            var summaryArguments = new (string Name, object? Value)[]
            {
                ("@BranchName", selectedBranch), ("@FromDate", from), ("@ToDate", to),
                ("@PreviousFrom", previousFrom), ("@PreviousTo", previousTo)
            };
            var chartArguments = new (string Name, object? Value)[]
            {
                ("@BranchName", selectedBranch), ("@FromDate", from), ("@ToDate", to)
            };

            const string summarySql = @"SELECT
(SELECT ISNULL(SUM(p.AmountPaid),0) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)) grossRevenue,
(SELECT ISNULL(SUM(p.AmountPaid),0) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)) previousGrossRevenue,
(SELECT COUNT(1) FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)) totalOrders,
(SELECT COUNT(DISTINCT o.PrintOrderId) FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND (o.Status=N'Completed' OR o.ProductionStatus=N'Completed') AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)) completedOrders,
(SELECT COUNT(DISTINCT o.ClientId) FROM dbo.PrintOrders o INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND c.IsActive=1 AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)) activeClients,
(SELECT COUNT(1) FROM dbo.Clients c WHERE c.IsActive=1 AND NOT EXISTS(SELECT 1 FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.ClientId=c.ClientId AND o.CreatedAt>=DATEADD(day,-60,GETDATE()) AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName))) atRiskClients,
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)),0)-ISNULL((SELECT SUM(COALESCE(actual.BatchCost+ISNULL(m.UnitCost,0)*actual.UnpricedQuantity,CASE WHEN LOWER(REPLACE(REPLACE(m.UnitOfMeasure,N' ',N''),N'.',N'')) IN(N'sqft',N'squarefoot',N'squarefeet') THEN o.WidthInches*o.HeightInches/144.0*o.Quantity*COALESCE(m.UnitCost,0) ELSE o.Quantity*COALESCE(m.UnitCost,0) END)) FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId AND m.BranchId=o.BranchId OUTER APPLY(SELECT SUM(ABS(mm.Quantity)*ISNULL(batch.UnitCost,0)) BatchCost,SUM(CASE WHEN batch.UnitCost IS NULL THEN ABS(mm.Quantity) ELSE 0 END) UnpricedQuantity FROM dbo.MaterialMovements mm LEFT JOIN dbo.MaterialStockBatches batch ON batch.BatchId=mm.BatchId WHERE mm.BranchId=o.BranchId AND mm.MaterialId=o.MaterialId AND mm.ReferenceCode=o.TicketNumber AND mm.MovementType=N'Production Usage') actual WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)),0) grossMargin;";
            var summary = (await QueryAsync(actor.Connection, summarySql, cancellationToken, null, summaryArguments)).FirstOrDefault() ?? new Dictionary<string, object?>();

            const string monthlyRevenueSql = @"SELECT CONVERT(NVARCHAR(7),DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1),120) Label,b.BranchName Branch,SUM(p.AmountPaid) Value
FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId
 WHERE p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND b.Status=N'Active' AND (@BranchName=N'' OR b.BranchName=@BranchName)
GROUP BY DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1),b.BranchName ORDER BY DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1),b.BranchName;";
            const string categorySql = @"SELECT ISNULL(NULLIF(LTRIM(RTRIM(o.ProductCategory)),N''),N'Uncategorized') Label,ISNULL(SUM(o.TotalAmount),0) Value,COUNT(DISTINCT o.PrintOrderId) Orders
FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId
WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)
GROUP BY ISNULL(NULLIF(LTRIM(RTRIM(o.ProductCategory)),N''),N'Uncategorized') ORDER BY Value DESC;";
            const string activitySql = @"SELECT segment.Label,COUNT(1) Value FROM
(
    SELECT CASE WHEN activity.LastOrder IS NULL OR activity.LastOrder<DATEADD(day,-60,GETDATE()) THEN N'At risk' WHEN activity.TotalOrders=1 THEN N'New' ELSE N'Returning' END Label
    FROM dbo.Clients c OUTER APPLY
    (
        SELECT COUNT(1) TotalOrders,MAX(o.CreatedAt) LastOrder,SUM(CASE WHEN o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate THEN 1 ELSE 0 END) PeriodOrders
        FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId
        WHERE o.ClientId=c.ClientId AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)
    ) activity
    WHERE c.IsActive=1 AND (activity.PeriodOrders>0 OR activity.LastOrder IS NULL OR activity.LastOrder<DATEADD(day,-60,GETDATE()))
) segment GROUP BY segment.Label ORDER BY CASE segment.Label WHEN N'Returning' THEN 1 WHEN N'New' THEN 2 ELSE 3 END;";
            const string branchComparisonSql = @"SELECT b.BranchName Label,ISNULL(revenue.Value,0) Value
FROM dbo.Branches b LEFT JOIN
(
    SELECT o.BranchId,SUM(p.AmountPaid) Value FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId
     WHERE p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled')
    GROUP BY o.BranchId
) revenue ON revenue.BranchId=b.BranchId
WHERE b.Status=N'Active' AND (@BranchName=N'' OR b.BranchName=@BranchName) ORDER BY Value DESC,b.BranchName;";
            const string pipelineSql = @"SELECT N'Queued' Label,COUNT(DISTINCT CASE WHEN stage.Status IN(N'Queued',N'Pending',N'Awaiting Production') THEN o.PrintOrderId END) Value,1 Sort
FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId CROSS APPLY(SELECT CASE WHEN o.Status=N'Completed' OR o.ProductionStatus=N'Completed' THEN N'Completed' ELSE COALESCE(NULLIF(o.ProductionStatus,N''),NULLIF(o.Status,N''),N'Queued') END Status) stage
WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)
UNION ALL SELECT N'Printing',COUNT(DISTINCT o.PrintOrderId),2 FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Printing',N'In Production') AND (@BranchName=N'' OR b.BranchName=@BranchName)
UNION ALL SELECT N'Ready for Pickup',COUNT(DISTINCT o.PrintOrderId),3 FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Ready for Pickup',N'Ready') AND (@BranchName=N'' OR b.BranchName=@BranchName)
UNION ALL SELECT N'Completed',COUNT(DISTINCT o.PrintOrderId),4 FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (o.Status=N'Completed' OR o.ProductionStatus=N'Completed') AND (@BranchName=N'' OR b.BranchName=@BranchName)
ORDER BY Sort;";
            const string costMarginSql = @"WITH OrderFinancials AS
(
     SELECT o.PrintOrderId,o.CreatedAt,ISNULL(paid.GrossRevenue,0) GrossRevenue,COALESCE(actual.BatchCost+ISNULL(m.UnitCost,0)*actual.UnpricedQuantity,CASE WHEN LOWER(REPLACE(REPLACE(m.UnitOfMeasure,N' ',N''),N'.',N'')) IN(N'sqft',N'squarefoot',N'squarefeet') THEN o.WidthInches*o.HeightInches/144.0*o.Quantity*COALESCE(m.UnitCost,0) ELSE o.Quantity*COALESCE(m.UnitCost,0) END) MaterialCost
 FROM dbo.PrintOrders o INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId AND m.BranchId=o.BranchId
OUTER APPLY(SELECT SUM(p.AmountPaid) GrossRevenue FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0) paid
 OUTER APPLY(SELECT SUM(ABS(mm.Quantity)*ISNULL(batch.UnitCost,0)) BatchCost,SUM(CASE WHEN batch.UnitCost IS NULL THEN ABS(mm.Quantity) ELSE 0 END) UnpricedQuantity FROM dbo.MaterialMovements mm LEFT JOIN dbo.MaterialStockBatches batch ON batch.BatchId=mm.BatchId WHERE mm.BranchId=o.BranchId AND mm.MaterialId=o.MaterialId AND mm.ReferenceCode=o.TicketNumber AND mm.MovementType=N'Production Usage') actual
     WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND o.Status NOT IN(N'Voided',N'Refunded',N'Cancelled') AND (@BranchName=N'' OR b.BranchName=@BranchName)
)
SELECT CONVERT(NVARCHAR(7),DATEFROMPARTS(YEAR(CreatedAt),MONTH(CreatedAt),1),120) Label,SUM(GrossRevenue) GrossRevenue,SUM(MaterialCost) MaterialCost,SUM(GrossRevenue-MaterialCost) GrossMargin
FROM OrderFinancials GROUP BY DATEFROMPARTS(YEAR(CreatedAt),MONTH(CreatedAt),1) ORDER BY DATEFROMPARTS(YEAR(CreatedAt),MONTH(CreatedAt),1);";

            var charts = new Dictionary<string, object?>
            {
                ["monthlyRevenue"] = await QueryAsync(actor.Connection, monthlyRevenueSql, cancellationToken, null, chartArguments),
                ["serviceVolume"] = await QueryAsync(actor.Connection, categorySql, cancellationToken, null, chartArguments),
                ["customerActivity"] = await QueryAsync(actor.Connection, activitySql, cancellationToken, null, chartArguments),
                ["branchComparison"] = await QueryAsync(actor.Connection, branchComparisonSql, cancellationToken, null, chartArguments),
                ["orderPipeline"] = await QueryAsync(actor.Connection, pipelineSql, cancellationToken, null, chartArguments),
                ["costProfit"] = await QueryAsync(actor.Connection, costMarginSql, cancellationToken, null, chartArguments)
            };

            return Ok(new { summary, charts });
        }
        catch (Exception exception) { return ServiceError(exception, "Admin analytics could not be loaded"); }
    }
}
