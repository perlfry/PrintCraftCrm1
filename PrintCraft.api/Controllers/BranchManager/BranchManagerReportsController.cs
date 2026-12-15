using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/reports")]
public sealed class BranchManagerReportsController : BranchManagerControllerBase
{
    public BranchManagerReportsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet("exports")]
    public async Task<IActionResult> GetRecentExports(CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(manager.Connection, manager.BranchId, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Branch reports require a Growth or Enterprise subscription." });
            const string sql = @"SELECT TOP (20) LogId,Details,CreatedAt FROM dbo.AuditLogs
WHERE BranchId=@BranchId AND Module=N'Reports' AND Action=N'Report Exported' ORDER BY CreatedAt DESC,LogId DESC;";
            await using var command = new SqlCommand(sql, manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            return Ok(await ReadListAsync(command, reader =>
            {
                var details = Text(reader, 1);
                return new BranchReportExportRecord
                {
                    LogId = Integer(reader, 0), Reference = AuditPart(details, "Reference"), Title = AuditPart(details, "Title"),
                    Format = AuditPart(details, "Format"), SizeBytes = long.TryParse(AuditPart(details, "SizeBytes"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) ? size : 0,
                    FromDate = AuditPart(details, "FromDate"), ToDate = AuditPart(details, "ToDate"), CompareWith = AuditPart(details, "CompareWith"),
                    IncludeSections = AuditPart(details, "IncludeSections"), CreatedAt = reader.GetDateTime(2)
                };
            }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Recent branch exports could not be loaded"); }
    }

    [HttpPost("exported")]
    public async Task<IActionResult> LogExported([FromBody] BranchReportExportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Reference) || string.IsNullOrWhiteSpace(request.Title) || request.SizeBytes <= 0)
                return BadRequest(new { error = "Report reference, title, and file size are required." });
            if (request.Format != "PDF document" && request.Format != "Excel spreadsheet (.xlsx)" && request.Format != "CSV data")
                return BadRequest(new { error = "Choose PDF, Excel, or CSV format." });
            if (request.Title.Length > 100 || request.Reference.Length > 80 || request.FromDate.Length != 10 || request.ToDate.Length != 10)
                return BadRequest(new { error = "The report metadata is invalid." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(manager.Connection, manager.BranchId, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Branch reports require a Growth or Enterprise subscription." });
            var details = "Reference=" + request.Reference.Trim() + "; Title=" + request.Title.Trim() + "; Format=" + request.Format + "; SizeBytes=" + request.SizeBytes.ToString(CultureInfo.InvariantCulture) + "; FromDate=" + request.FromDate + "; ToDate=" + request.ToDate + "; CompareWith=" + request.CompareWith + "; IncludeSections=" + request.IncludeSections;
            await AuditLogger.LogAsync(manager.Connection, null, null, manager.BranchId, "Branch Manager", manager.Username, "Reports", "Report Exported", details, cancellationToken);
            return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "The report export could not be recorded"); }
    }

    [HttpGet]
    public async Task<IActionResult> GetReport([FromQuery] string? type, [FromQuery] DateTime fromDate, [FromQuery] DateTime toDate, [FromQuery] string? compare, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(type)) return BadRequest(new { error = "Choose a report type." });
            if (toDate <= fromDate || (toDate - fromDate).TotalDays > 366) return BadRequest(new { error = "The report period must be valid and no longer than one year." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(manager.Connection, manager.BranchId, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Branch reports require a Growth or Enterprise subscription." });
            var response = new BranchReportsResponse { BranchName = manager.BranchName };
            var comparison = string.IsNullOrWhiteSpace(compare) ? "Previous week" : compare.Trim();
            if (comparison != "Previous week" && comparison != "Previous month" && comparison != "Same period last year" && comparison != "No comparison") return BadRequest(new { error = "Choose a supported comparison period." });
            DateTime previousFrom, previousTo;
            if (comparison == "Same period last year") { previousFrom = fromDate.AddYears(-1); previousTo = toDate.AddYears(-1); }
            else if (comparison == "Previous month") { previousFrom = fromDate.AddMonths(-1); previousTo = toDate.AddMonths(-1); }
            else if (comparison == "Previous week") { previousFrom = fromDate.AddDays(-7); previousTo = toDate.AddDays(-7); }
            else { previousFrom = fromDate; previousTo = fromDate; }
            response.WeeklyMetrics = await GetPerformanceAsync(manager, fromDate, toDate, previousFrom, previousTo, comparison == "No comparison", cancellationToken);
            response.Details = await GetDetailRowsAsync(manager, type, fromDate, toDate, cancellationToken);
            return Ok(response);
        }
        catch (Exception exception) { return ServiceError(exception, "Branch report service operation failed"); }
    }

    [HttpPost("printed")]
    public async Task<IActionResult> LogPrinted([FromBody] BranchReportPrintedRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Reference) || string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new { error = "Report reference and title are required." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            if (!await SubscriptionFeatureAccess.CanUseBusinessIntelligenceAsync(manager.Connection, manager.BranchId, null, cancellationToken)) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Branch reports require a Growth or Enterprise subscription." });
            await AuditLogger.LogAsync(manager.Connection, null, null, manager.BranchId, "Branch Manager", manager.Username, "Reports", "Report Printed", request.Reference + " | " + request.Title, cancellationToken); return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Report print event could not be recorded"); }
    }

    private async Task<List<BranchWeeklyMetric>> GetPerformanceAsync(BranchManagerContext manager, DateTime from, DateTime to, DateTime previousFrom, DateTime previousTo, bool noComparison, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT N'Branch revenue' AS Metric,
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0) AS CurrentValue,
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0) AS PreviousValue
UNION ALL SELECT N'Completed tickets',CAST((SELECT COUNT(1) FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To) AS DECIMAL(18,2)),CAST((SELECT COUNT(1) FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@PreviousFrom AND o.ProductionCompletedAt<@PreviousTo) AS DECIMAL(18,2))
UNION ALL SELECT N'On-time delivery',CAST(CASE WHEN COUNT(1)=0 THEN 0 ELSE 100.0*SUM(CASE WHEN DueDate IS NULL OR CONVERT(date,ProductionCompletedAt)<=CONVERT(date,DueDate) THEN 1 ELSE 0 END)/COUNT(1) END AS DECIMAL(18,2)),CAST((SELECT CASE WHEN COUNT(1)=0 THEN 0 ELSE 100.0*SUM(CASE WHEN DueDate IS NULL OR CONVERT(date,ProductionCompletedAt)<=CONVERT(date,DueDate) THEN 1 ELSE 0 END)/COUNT(1) END FROM dbo.PrintOrders WHERE BranchId=@BranchId AND Status=N'Completed' AND ProductionCompletedAt>=@PreviousFrom AND ProductionCompletedAt<@PreviousTo) AS DECIMAL(18,2)) FROM dbo.PrintOrders WHERE BranchId=@BranchId AND Status=N'Completed' AND ProductionCompletedAt>=@From AND ProductionCompletedAt<@To
UNION ALL SELECT N'Average turnaround',ISNULL((SELECT AVG(CAST(DATEDIFF(minute,o.CreatedAt,o.ProductionCompletedAt) AS DECIMAL(18,2)))/60.0 FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To),0),ISNULL((SELECT AVG(CAST(DATEDIFF(minute,o.CreatedAt,o.ProductionCompletedAt) AS DECIMAL(18,2)))/60.0 FROM dbo.PrintOrders o WHERE o.BranchId=@BranchId AND o.Status=N'Completed' AND o.ProductionCompletedAt>=@PreviousFrom AND o.ProductionCompletedAt<@PreviousTo),0)
UNION ALL SELECT N'Refunds issued',ISNULL((SELECT SUM(r.Amount) FROM dbo.VoidRefundRequests r WHERE r.BranchId=@BranchId AND r.RequestType=N'Refund' AND r.Status=N'Approved' AND EXISTS(SELECT 1 FROM dbo.AuditLogs a WHERE a.Module=N'Voids & Refunds' AND a.Action=N'Approved' AND a.CreatedAt>=@From AND a.CreatedAt<@To AND a.Details LIKE N'%invoice '+r.InvoiceCode+N' (ticket '+r.TicketNumber+N')%')),0),ISNULL((SELECT SUM(r.Amount) FROM dbo.VoidRefundRequests r WHERE r.BranchId=@BranchId AND r.RequestType=N'Refund' AND r.Status=N'Approved' AND EXISTS(SELECT 1 FROM dbo.AuditLogs a WHERE a.Module=N'Voids & Refunds' AND a.Action=N'Approved' AND a.CreatedAt>=@PreviousFrom AND a.CreatedAt<@PreviousTo AND a.Details LIKE N'%invoice '+r.InvoiceCode+N' (ticket '+r.TicketNumber+N')%')),0)
UNION ALL SELECT N'Machine downtime',CAST((SELECT COUNT(1) FROM dbo.AuditLogs a WHERE a.BranchId=@BranchId AND a.Module=N'Machine Downtime' AND a.Action=N'Status Changed' AND a.CreatedAt>=@From AND a.CreatedAt<@To) AS DECIMAL(18,2)),CAST((SELECT COUNT(1) FROM dbo.AuditLogs a WHERE a.BranchId=@BranchId AND a.Module=N'Machine Downtime' AND a.Action=N'Status Changed' AND a.CreatedAt>=@PreviousFrom AND a.CreatedAt<@PreviousTo) AS DECIMAL(18,2))
UNION ALL SELECT N'Materials consumed',ISNULL((SELECT SUM(m.Quantity) FROM dbo.MaterialMovements m WHERE m.BranchId=@BranchId AND m.MovementType=N'Production Usage' AND m.CreatedAt>=@From AND m.CreatedAt<@To),0),ISNULL((SELECT SUM(m.Quantity) FROM dbo.MaterialMovements m WHERE m.BranchId=@BranchId AND m.MovementType=N'Production Usage' AND m.CreatedAt>=@PreviousFrom AND m.CreatedAt<@PreviousTo),0);";
        await using var command = new SqlCommand(sql, manager.Connection);
        Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@From", SqlDbType.DateTime2, from); Add(command, "@To", SqlDbType.DateTime2, to); Add(command, "@PreviousFrom", SqlDbType.DateTime2, previousFrom); Add(command, "@PreviousTo", SqlDbType.DateTime2, previousTo);
        return await ReadListAsync(command, reader =>
        {
            var metric = Text(reader, 0); var current = Decimal(reader, 1); var previous = Decimal(reader, 2);
            var difference = current - previous;
            var lowerIsBetter = metric == "Average turnaround" || metric == "Refunds issued" || metric == "Machine downtime" || metric == "Materials consumed";
            return new BranchWeeklyMetric { Metric = metric, ThisWeek = FormatMetric(metric, current), LastWeek = noComparison ? "—" : FormatMetric(metric, previous), Change = noComparison ? "—" : FormatChange(metric, difference), Difference = difference, HasComparison = !noComparison, IsImprovement = lowerIsBetter ? difference < 0 : difference > 0 };
        }, cancellationToken);
    }

    private async Task<List<BranchReportDetail>> GetDetailRowsAsync(BranchManagerContext manager, string type, DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        string sql;
        if (type == "Branch performance")
            sql = @"SELECT N'Collection' AS RecordType,o.TicketNumber AS Reference,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS Person,CONCAT(p.InvoiceNumber,N' · ',CONVERT(NVARCHAR(20),p.PaidAt,106)) AS Detail,p.AmountPaid AS Amount,ISNULL(p.InvoiceStatus,N'Unpaid') AS Status,p.PaidAt AS CreatedAt
FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')
UNION ALL SELECT N'Staff',N'',LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))),CONCAT(N'Completed tickets: ',COUNT(DISTINCT CASE WHEN o.Status=N'Completed' THEN o.PrintOrderId END),N'; Average turnaround: ',CAST(ISNULL(AVG(CASE WHEN o.ProductionStartedAt IS NOT NULL AND o.ProductionCompletedAt IS NOT NULL THEN DATEDIFF(minute,o.ProductionStartedAt,o.ProductionCompletedAt)/60.0 END),0) AS DECIMAL(8,1)),N' hrs'),CAST(COUNT(DISTINCT CASE WHEN o.Status=N'Completed' THEN o.PrintOrderId END) AS DECIMAL(18,2)),CASE WHEN u.IsActive=1 THEN N'Active' ELSE N'Inactive' END,MAX(o.ProductionCompletedAt)
FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username LEFT JOIN dbo.PrintOrders o ON o.BranchId=@BranchId AND (o.CreatedByStaffUserId=s.StaffUserId OR o.ProductionStaffUserId=s.StaffUserId OR o.AssignedStaffId=u.UserId) AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND s.RoleName IN(N'Front Desk',N'FrontDesk',N'Production') GROUP BY s.StaffUserId,s.FirstName,s.MiddleName,s.LastName,u.IsActive
UNION ALL SELECT N'Material movement',m.MaterialCode,m.MaterialName,CONCAT(mv.MovementType,N' · Qty ',mv.Quantity,N' ',m.Unit),CAST(mv.Quantity AS DECIMAL(18,2)),mv.MovementType,mv.CreatedAt FROM dbo.MaterialMovements mv INNER JOIN dbo.Materials m ON m.MaterialId=mv.MaterialId WHERE mv.BranchId=@BranchId AND mv.CreatedAt>=@From AND mv.CreatedAt<@To
UNION ALL SELECT N'Downtime',N'',a.Username,a.Details,CAST(0 AS DECIMAL(18,2)),a.Action,a.CreatedAt FROM dbo.AuditLogs a WHERE a.BranchId=@BranchId AND a.Module=N'Machine Downtime' AND a.CreatedAt>=@From AND a.CreatedAt<@To
UNION ALL SELECT N'Override',CONCAT(N'OV-',r.RequestId),r.RequestedBy,CONCAT(r.RequestType,N' · ',r.TicketNumber,N' / ',r.InvoiceCode,N' · ',r.Reason),r.Amount,r.Status,r.CreatedAt FROM dbo.VoidRefundRequests r WHERE r.BranchId=@BranchId AND r.CreatedAt>=@From AND r.CreatedAt<@To
UNION ALL SELECT N'Feedback',CONVERT(NVARCHAR(30),f.FeedbackId),LTRIM(RTRIM(CONCAT(c.FirstName,N' ',c.LastName))),CONCAT(f.Type,N' · ',f.TicketNumber,N' · ',f.Subject),CAST(0 AS DECIMAL(18,2)),f.ResolutionStatus,f.CreatedAt FROM dbo.FeedbackComplaints f INNER JOIN dbo.Clients c ON c.ClientId=f.ClientId WHERE f.BranchId=@BranchId AND f.CreatedAt>=@From AND f.CreatedAt<@To ORDER BY CreatedAt DESC;";
        else if (type == "Staff Productivity & Turnaround Report" || type == "Staff Throughput")
            sql = @"SELECT N'Staff' AS RecordType,N'' AS Reference,LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))) AS Person,
CONCAT(N'Completed: ',COUNT(DISTINCT CASE WHEN o.Status=N'Completed' THEN o.PrintOrderId END),N'; On-time: ',CAST(CASE WHEN COUNT(DISTINCT CASE WHEN o.Status=N'Completed' THEN o.PrintOrderId END)=0 THEN 0 ELSE 100.0*COUNT(DISTINCT CASE WHEN o.Status=N'Completed' AND (o.DueDate IS NULL OR o.ProductionCompletedAt<=o.DueDate) THEN o.PrintOrderId END)/COUNT(DISTINCT CASE WHEN o.Status=N'Completed' THEN o.PrintOrderId END) END AS DECIMAL(5,1)),N'%; Avg turnaround: ',CAST(ISNULL(AVG(CASE WHEN o.Status=N'Completed' AND o.ProductionStartedAt IS NOT NULL AND o.ProductionCompletedAt IS NOT NULL THEN DATEDIFF(minute,o.ProductionStartedAt,o.ProductionCompletedAt)/60.0 END),0) AS DECIMAL(8,1)),N' hrs') AS Detail,CAST(COUNT(DISTINCT CASE WHEN o.Status=N'Completed' THEN o.PrintOrderId END) AS DECIMAL(18,2)) AS Amount,CASE WHEN u.IsActive=1 THEN N'Active' ELSE N'Inactive' END AS Status,MAX(o.ProductionCompletedAt) AS CreatedAt
FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username LEFT JOIN dbo.PrintOrders o ON o.BranchId=@BranchId AND (o.CreatedByStaffUserId=s.StaffUserId OR o.ProductionStaffUserId=s.StaffUserId OR o.AssignedStaffId=u.UserId) AND o.ProductionCompletedAt>=@From AND o.ProductionCompletedAt<@To
WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND s.RoleName IN(N'Front Desk',N'FrontDesk',N'Production') GROUP BY s.StaffUserId,s.FirstName,s.MiddleName,s.LastName,u.Role,u.IsActive ORDER BY u.Role,s.FirstName,s.LastName;";
        else if (type == "Material Movement")
            sql = @"SELECT N'Movement' AS RecordType,m.MaterialCode AS Reference,m.MaterialName AS Person,CONCAT(mv.MovementType,N' · Qty ',mv.Quantity,N' ',m.Unit) AS Detail,CAST(mv.Quantity AS DECIMAL(18,2)) AS Amount,mv.MovementType AS Status,mv.CreatedAt AS CreatedAt
FROM dbo.MaterialMovements mv INNER JOIN dbo.Materials m ON m.MaterialId=mv.MaterialId WHERE mv.BranchId=@BranchId AND mv.CreatedAt>=@From AND mv.CreatedAt<@To ORDER BY mv.CreatedAt DESC;";
        else if (type == "Material Stock & Usage Report")
            sql = @"SELECT N'Material' AS RecordType,m.MaterialCode AS Reference,m.Category AS Person,CONCAT(N'On hand: ',ISNULL(m.CurrentStock,m.QuantityOnHand),N' ',m.Unit,N'; Consumed: ',ISNULL(u.Consumed,0),N'; Reorder level: ',m.ReorderLevel) AS Detail,ISNULL(m.CurrentStock,m.QuantityOnHand) AS Amount,CASE WHEN ISNULL(m.CurrentStock,m.QuantityOnHand)<=0 THEN N'Critical' WHEN ISNULL(m.CurrentStock,m.QuantityOnHand)<=m.ReorderLevel THEN N'Low Stock' ELSE N'In Stock' END AS Status,m.LastUpdatedAt AS CreatedAt
FROM dbo.Materials m OUTER APPLY(SELECT SUM(mv.Quantity) AS Consumed FROM dbo.MaterialMovements mv WHERE mv.MaterialId=m.MaterialId AND mv.BranchId=@BranchId AND mv.MovementType=N'Production Usage' AND mv.CreatedAt>=@From AND mv.CreatedAt<@To) u WHERE m.BranchId=@BranchId AND m.IsActive=1 ORDER BY m.MaterialName;";
        else if (type == "Machine Downtime & Maintenance Report")
            sql = @"SELECT N'Equipment' AS RecordType,e.MachineName AS Reference,e.MachineType AS Person,COALESCE(e.DowntimeReason,N'') AS Detail,CAST(CASE WHEN e.Status=N'Down' THEN DATEDIFF(minute,e.UpdatedAt,GETDATE()) ELSE 0 END AS DECIMAL(18,2)) AS Amount,e.Status AS Status,e.UpdatedAt AS CreatedAt FROM dbo.Equipment e WHERE e.BranchId=@BranchId AND e.UpdatedAt>=@From AND e.UpdatedAt<@To ORDER BY e.UpdatedAt DESC;";
        else if (type == "Voids, Refunds & Escalations Audit")
            sql = @"SELECT N'Override' AS RecordType,CONCAT(N'OV-',r.RequestId) AS Reference,r.RequestedBy AS Person,CONCAT(r.RequestType,N' · ',r.TicketNumber,N' / ',r.InvoiceCode,N' · ',r.Reason) AS Detail,r.Amount AS Amount,r.Status AS Status,r.CreatedAt AS CreatedAt FROM dbo.VoidRefundRequests r WHERE r.BranchId=@BranchId AND r.CreatedAt>=@From AND r.CreatedAt<@To
UNION ALL SELECT N'Feedback',CONVERT(NVARCHAR(30),f.FeedbackId),LTRIM(RTRIM(CONCAT(c.FirstName,N' ',c.LastName))),CONCAT(f.Type,N' · ',f.TicketNumber,N' · ',f.Subject),CAST(0 AS DECIMAL(18,2)),f.ResolutionStatus,f.CreatedAt FROM dbo.FeedbackComplaints f INNER JOIN dbo.Clients c ON c.ClientId=f.ClientId WHERE f.BranchId=@BranchId AND f.CreatedAt>=@From AND f.CreatedAt<@To ORDER BY CreatedAt DESC;";
        else if (type == "Branch Sales & Collections Report" || type == "Sales & Collections" || type == "Branch performance")
            sql = @"SELECT N'Collection' AS RecordType,o.TicketNumber AS Reference,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS Person,CONCAT(p.InvoiceNumber,N' · ',CONVERT(NVARCHAR(20),p.PaidAt,106)) AS Detail,p.AmountPaid AS Amount,ISNULL(p.InvoiceStatus,N'Unpaid') AS Status,p.PaidAt AS CreatedAt
FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId WHERE o.BranchId=@BranchId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') ORDER BY p.PaidAt DESC;";
        else return new List<BranchReportDetail>();
        await using var command = new SqlCommand(sql, manager.Connection); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@From", SqlDbType.DateTime2, from); Add(command, "@To", SqlDbType.DateTime2, to);
        return await ReadListAsync(command, reader => new BranchReportDetail { RecordType = Text(reader, 0), Reference = Text(reader, 1), ClientOrStaff = Text(reader, 2), Detail = Text(reader, 3), Amount = Decimal(reader, 4), Status = Text(reader, 5), CreatedAt = NullableDate(reader, 6) }, cancellationToken);
    }

    private static string FormatMetric(string metric, decimal value)
    {
        if (metric == "Branch revenue" || metric == "Refunds issued") return "PHP " + value.ToString("N2", CultureInfo.CurrentCulture);
        if (metric == "On-time delivery") return value.ToString("N1", CultureInfo.CurrentCulture) + "%";
        if (metric == "Average turnaround") return value.ToString("N1", CultureInfo.CurrentCulture) + " hrs";
        return value.ToString(metric == "Materials consumed" ? "N2" : "N0", CultureInfo.CurrentCulture);
    }
    private static string FormatChange(string metric, decimal difference)
    {
        var sign = difference > 0 ? "+" : difference < 0 ? "-" : string.Empty; var value = Math.Abs(difference);
        if (metric == "Branch revenue" || metric == "Refunds issued") return sign + "PHP " + value.ToString("N2", CultureInfo.CurrentCulture);
        if (metric == "On-time delivery") return sign + value.ToString("N1", CultureInfo.CurrentCulture) + " pp";
        if (metric == "Average turnaround") return sign + value.ToString("N1", CultureInfo.CurrentCulture) + " hrs";
        return sign + value.ToString(metric == "Materials consumed" ? "N2" : "N0", CultureInfo.CurrentCulture);
    }

    private static string AuditPart(string details, string key)
    {
        var prefix = key + "=";
        foreach (var part in details.Split(';'))
        {
            var value = part.Trim();
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return value.Substring(prefix.Length).Trim();
        }
        return string.Empty;
    }
}

public sealed class BranchReportsResponse { public string BranchName { get; set; } = string.Empty; public List<BranchWeeklyMetric> WeeklyMetrics { get; set; } = new(); public List<BranchReportDetail> Details { get; set; } = new(); }
public sealed class BranchWeeklyMetric { public string Metric { get; set; } = string.Empty; public string ThisWeek { get; set; } = string.Empty; public string LastWeek { get; set; } = string.Empty; public string Change { get; set; } = string.Empty; public decimal Difference { get; set; } public bool HasComparison { get; set; } public bool IsImprovement { get; set; } }
public sealed class BranchReportDetail { public string RecordType { get; set; } = string.Empty; public string Reference { get; set; } = string.Empty; public string ClientOrStaff { get; set; } = string.Empty; public string Detail { get; set; } = string.Empty; public decimal Amount { get; set; } public string Status { get; set; } = string.Empty; public DateTime? CreatedAt { get; set; } }
public sealed class BranchReportPrintedRequest { public string Reference { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; }
public sealed class BranchReportExportRequest { public string Reference { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; public string Format { get; set; } = string.Empty; public long SizeBytes { get; set; } public string FromDate { get; set; } = string.Empty; public string ToDate { get; set; } = string.Empty; public string CompareWith { get; set; } = string.Empty; public string IncludeSections { get; set; } = string.Empty; }
public sealed class BranchReportExportRecord { public int LogId { get; set; } public string Reference { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; public string Format { get; set; } = string.Empty; public long SizeBytes { get; set; } public string FromDate { get; set; } = string.Empty; public string ToDate { get; set; } = string.Empty; public string CompareWith { get; set; } = string.Empty; public string IncludeSections { get; set; } = string.Empty; public DateTime CreatedAt { get; set; } }
