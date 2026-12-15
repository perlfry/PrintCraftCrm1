using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/reports")]
public sealed class AdminExecutiveReportsController : AdminControllerBase
{
    public AdminExecutiveReportsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetReport([FromQuery] int adminUserId, [FromQuery] string reportType, [FromQuery] string? branchName, [FromQuery] DateTime fromDate, [FromQuery] DateTime toDate, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(actor.Connection, null, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Executive reports require a Growth or Enterprise subscription." });
            if (toDate.Date < fromDate.Date) return BadRequest(new { error = "The report end date must be on or after the start date." });
            int? branchId = null;
            if (!string.IsNullOrWhiteSpace(branchName))
            {
                var branch = await QueryAsync(actor.Connection, "SELECT BranchId FROM dbo.Branches WHERE BranchName=@Name", cancellationToken, null, ("@Name", branchName));
                if (branch.Count == 0) return BadRequest(new { error = "The selected branch was not found." });
                branchId = Convert.ToInt32(branch[0]["BranchId"], CultureInfo.InvariantCulture);
            }
            var parameters = new (string Name, object? Value)[] { ("@BranchId", branchId), ("@FromDate", fromDate.Date), ("@ToDate", toDate.Date.AddDays(1)) };
            const string summarySql = @"SELECT
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND (@BranchId IS NULL OR o.BranchId=@BranchId)),0) grossRevenue,
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE p.PaidAt>=@FromDate AND p.PaidAt<@ToDate AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND (@BranchId IS NULL OR o.BranchId=@BranchId)),0)-ISNULL((SELECT SUM(o.Quantity*ISNULL(m.UnitCost,0)) FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND (@BranchId IS NULL OR o.BranchId=@BranchId)),0) grossMargin,
(SELECT COUNT(DISTINCT o.PrintOrderId) FROM dbo.PrintOrders o WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND (o.Status=N'Completed' OR o.ProductionStatus=N'Completed') AND ISNULL(o.IsArchived,0)=0 AND (@BranchId IS NULL OR o.BranchId=@BranchId)) completedOrders,
(SELECT COUNT(DISTINCT o.ClientId) FROM dbo.PrintOrders o INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND c.IsActive=1 AND ISNULL(o.IsArchived,0)=0 AND (@BranchId IS NULL OR o.BranchId=@BranchId)) activeClients;";
            var summary = (await QueryAsync(actor.Connection, summarySql, cancellationToken, null, parameters)).FirstOrDefault() ?? new Dictionary<string, object?>();
            var rows = await GetReportRowsAsync(actor.Connection, reportType, cancellationToken, parameters);
            return Ok(new { summary, rows });
        }
        catch (Exception exception) { return ServiceError(exception, "The executive report could not be generated"); }
    }

    private static Task<List<Dictionary<string, object?>>> GetReportRowsAsync(Microsoft.Data.SqlClient.SqlConnection connection, string reportType, CancellationToken cancellationToken, params (string Name, object? Value)[] parameters)
    {
        var sql = reportType switch
        {
            "Executive sales summary" => BranchPerformanceSql,
            "Branch profitability & material cost" => BranchPerformanceSql,
            "Customer retention & loyalty audit" => @"SELECT CONCAT(c.FirstName,N' ',COALESCE(c.MiddleName+N' ',N''),c.LastName) Client,
orders.Orders,orders.Revenue,orders.MaterialCost,orders.GrossMargin,
CASE WHEN history.LastOrderAt IS NULL OR history.LastOrderAt<DATEADD(day,-60,@ToDate) THEN N'At risk' WHEN history.TotalOrders>1 THEN N'Returning' ELSE N'New' END Segment
FROM dbo.Clients c
OUTER APPLY(SELECT COUNT(1) Orders,ISNULL(SUM(o.TotalAmount),0) Revenue,ISNULL(SUM(o.Quantity*ISNULL(m.UnitCost,0)),0) MaterialCost,ISNULL(SUM(o.TotalAmount-o.Quantity*ISNULL(m.UnitCost,0)),0) GrossMargin FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId WHERE o.ClientId=c.ClientId AND o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND(@BranchId IS NULL OR o.BranchId=@BranchId)) orders
OUTER APPLY(SELECT COUNT(1) TotalOrders,MAX(o.CreatedAt) LastOrderAt FROM dbo.PrintOrders o WHERE o.ClientId=c.ClientId AND ISNULL(o.IsArchived,0)=0 AND(@BranchId IS NULL OR o.BranchId=@BranchId)) history
WHERE c.IsActive=1 AND orders.Orders>0 ORDER BY Client;",
            "Order fulfillment & pipeline" => @"SELECT stages.Status,COUNT(DISTINCT o.PrintOrderId) Orders,ISNULL(SUM(o.TotalAmount),0) Revenue,ISNULL(SUM(o.Quantity*ISNULL(m.UnitCost,0)),0) MaterialCost,ISNULL(SUM(o.TotalAmount-o.Quantity*ISNULL(m.UnitCost,0)),0) GrossMargin
FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId
CROSS APPLY(SELECT CASE WHEN o.Status=N'Completed' OR o.ProductionStatus=N'Completed' THEN N'Completed' WHEN COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Ready for Pickup',N'Ready') THEN N'Ready for Pickup' WHEN COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Printing',N'In Production') THEN N'Printing' ELSE N'Queued' END Status) stages
WHERE o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0 AND(@BranchId IS NULL OR o.BranchId=@BranchId)
GROUP BY stages.Status ORDER BY CASE stages.Status WHEN N'Queued' THEN 1 WHEN N'Printing' THEN 2 WHEN N'Ready for Pickup' THEN 3 ELSE 4 END;",
            _ => throw new ArgumentException("Choose a supported executive report.")
        };
        return QueryAsync(connection, sql, cancellationToken, null, parameters);
    }

    private const string BranchPerformanceSql = @"SELECT b.BranchName Branch,COUNT(DISTINCT o.PrintOrderId) Orders,ISNULL(SUM(o.TotalAmount),0) Revenue,
ISNULL(SUM(o.Quantity*ISNULL(m.UnitCost,0)),0) MaterialCost,ISNULL(SUM(o.TotalAmount-o.Quantity*ISNULL(m.UnitCost,0)),0) GrossMargin,COUNT(DISTINCT o.ClientId) ActiveClients
FROM dbo.Branches b LEFT JOIN dbo.PrintOrders o ON o.BranchId=b.BranchId AND o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate AND ISNULL(o.IsArchived,0)=0
LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId
WHERE b.Status=N'Active' AND(@BranchId IS NULL OR b.BranchId=@BranchId)
GROUP BY b.BranchName ORDER BY Revenue DESC,b.BranchName;";
}
