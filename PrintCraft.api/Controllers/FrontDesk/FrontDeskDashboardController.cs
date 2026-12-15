using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.FrontDesk;

[ApiController]
[Route("api/frontdesk/dashboard")]
public sealed class FrontDeskDashboardController : ControllerBase
{
    private readonly string masterConnectionString;

    public FrontDeskDashboardController(IConfiguration configuration)
    {
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard([FromQuery] string period = "Today", [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null, CancellationToken cancellationToken = default)
    {
        DashboardDateRange dateRange;
        if (fromDate.HasValue || toDate.HasValue)
        {
            if (!DashboardDateRange.TryForDates(fromDate, toDate, out dateRange))
                return BadRequest("Choose a valid From and To date range.");
        }
        else if (!DashboardDateRange.TryFor(period, out dateRange))
            return BadRequest("Choose Today, Last 7 Days, This Month, or All Time.");
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            var data = new DashboardResponse();
            var orderDateFilter = " WHERE BranchId=@BranchId" + (dateRange.Start.HasValue ? " AND CreatedAt>=@StartDate AND CreatedAt<@EndDate" : string.Empty);
            await using (var command = new SqlCommand("SELECT COUNT(CASE WHEN Status NOT LIKE N'Archived|%' AND Status<>N'Completed' THEN 1 END),COUNT(CASE WHEN Status IN(N'Queued',N'Pending') THEN 1 END),COUNT(CASE WHEN Status IN(N'Printing',N'In Progress') THEN 1 END),COUNT(CASE WHEN Status=N'Ready for Pickup' THEN 1 END) FROM dbo.PrintOrders" + orderDateFilter + ";", connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                AddDateRange(command, dateRange);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    data.ActiveTickets = reader.GetInt32(0);
                    data.QueuedTickets = reader.GetInt32(1);
                    data.PrintingTickets = reader.GetInt32(2);
                    data.ReadyForPickup = reader.GetInt32(3);
                }
            }

            var paymentArchiveFilter = await HasColumnAsync(connection, "PaymentTransactions", "IsArchived", cancellationToken) ? " AND ISNULL(p.IsArchived,0)=0" : string.Empty;
            var hasInvoiceStatusColumn = await HasColumnAsync(connection, "PaymentTransactions", "InvoiceStatus", cancellationToken);
            var paymentInvoiceFilter = hasInvoiceStatusColumn ? " AND ISNULL(p.InvoiceStatus,N'') NOT IN (N'Voided',N'Refunded')" : string.Empty;
            var paymentSql = "SELECT p.AmountPaid,p.BalanceRemaining,p.PaidAt AS CreatedAt,CASE WHEN p.BalanceRemaining<=0 THEN N'Paid' WHEN p.AmountPaid>0 THEN N'Partial' ELSE N'Unpaid' END AS PaymentStatus,o.CreatedAt AS OrderCreatedAt FROM dbo.PaymentTransactions AS p INNER JOIN dbo.PrintOrders AS o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId" + paymentArchiveFilter + paymentInvoiceFilter + " ORDER BY p.PaidAt DESC;";
            await using (var command = new SqlCommand(paymentSql, connection))
            {
            command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    var amountPaid = reader.GetDecimal(0);
                    var balanceRemaining = reader.GetDecimal(1);
                    var paidAt = reader.GetDateTime(2);
                    var paymentStatus = Text(reader, 3);
                    var orderCreatedAt = reader.GetDateTime(4);
                    if (dateRange.Contains(orderCreatedAt) && (balanceRemaining > 0m || paymentStatus == "Partial" || paymentStatus == "Pending" || paymentStatus == "Unpaid")) data.PendingPayments++;
                    if (dateRange.Contains(paidAt)) data.TodaysRevenue += amountPaid;
                }
            }
            }

            var enquiryArchiveFilter = await HasColumnAsync(connection, "Enquiries", "IsArchived", cancellationToken) ? " AND IsArchived=0" : string.Empty;
            await using (var command = new SqlCommand("SELECT COUNT(1) FROM dbo.Enquiries WHERE BranchId=@BranchId AND Status<>N'Converted'" + enquiryArchiveFilter + ";", connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                data.PendingEnquiryCount = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }

            var complaintArchiveFilter = await HasColumnAsync(connection, "FeedbackComplaints", "IsArchived", cancellationToken) ? " AND IsArchived=0" : string.Empty;
            var feedbackDateFilter = dateRange.Start.HasValue ? " AND CreatedAt>=@StartDate AND CreatedAt<@EndDate" : string.Empty;
            await using (var command = new SqlCommand("SELECT COUNT(1) FROM dbo.FeedbackComplaints WHERE BranchId=@BranchId AND Type=N'Complaint' AND ResolutionStatus=N'Pending'" + complaintArchiveFilter + feedbackDateFilter + ";", connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                AddDateRange(command, dateRange);
                data.OpenComplaintCount = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }

            var clientDateFilter = dateRange.Start.HasValue ? "@HasDateRange=1 AND CreatedAt>=@StartDate AND CreatedAt<@EndDate" : "@HasDateRange=0";
            var activeClientDateFilter = dateRange.Start.HasValue ? " AND o.CreatedAt>=@StartDate AND o.CreatedAt<@EndDate" : string.Empty;
            var clientSql = "SELECT COUNT(1),COALESCE(SUM(CASE WHEN IsActive=1 THEN 1 ELSE 0 END),0),COALESCE(SUM(CASE WHEN " + clientDateFilter + " THEN 1 ELSE 0 END),0),(SELECT COUNT(DISTINCT o.ClientId) FROM dbo.PrintOrders o INNER JOIN dbo.Clients activeClient ON activeClient.ClientId=o.ClientId WHERE o.BranchId=@BranchId AND activeClient.IsActive=1 AND o.Status NOT LIKE N'Archived|%'" + activeClientDateFilter + ") FROM dbo.Clients;";
            await using (var command = new SqlCommand(clientSql, connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                command.Parameters.Add("@HasDateRange", System.Data.SqlDbType.Bit).Value = dateRange.Start.HasValue;
                AddDateRange(command, dateRange);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    data.TotalClients = reader.GetInt32(0);
                    data.ActiveClients = reader.GetInt32(1);
                    data.NewClients = reader.GetInt32(2);
                    data.ActiveClientsInRange = reader.GetInt32(3);
                }
            }

            var feedbackDateClause = dateRange.Start.HasValue ? " AND CreatedAt>=@StartDate AND CreatedAt<@EndDate" : string.Empty;
            var feedbackArchiveClause = await HasColumnAsync(connection, "FeedbackComplaints", "IsArchived", cancellationToken) ? " AND ISNULL(IsArchived,0)=0" : string.Empty;
            var feedbackSql = "SELECT COUNT(CASE WHEN ISNULL(ResolutionStatus,N'')<>N'Resolved' THEN 1 END),COUNT(1) FROM dbo.FeedbackComplaints WHERE BranchId=@BranchId" + feedbackArchiveClause + feedbackDateClause + ";";
            await using (var command = new SqlCommand(feedbackSql, connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                AddDateRange(command, dateRange);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    data.OpenFeedbackCount = reader.GetInt32(0);
                    data.TotalFeedbackCount = reader.GetInt32(1);
                }
            }

            var invoiceStatusFilter = hasInvoiceStatusColumn
                ? "ISNULL(InvoiceStatus,N'') NOT IN (N'Voided',N'Refunded')"
                : "1=1";
            var overdueInvoiceFilter = hasInvoiceStatusColumn
                ? " AND ISNULL(p.InvoiceStatus,N'') NOT IN (N'Voided',N'Refunded')"
                : string.Empty;
            var overdueSql = "SELECT COUNT(DISTINCT p.PaymentTransactionId) FROM dbo.PaymentTransactions AS p INNER JOIN dbo.PrintOrders AS o ON o.PrintOrderId=p.PrintOrderId WHERE o.BranchId=@BranchId AND p.BalanceRemaining>0 AND o.DueDate<CONVERT(date,GETDATE())" + paymentArchiveFilter + overdueInvoiceFilter + (dateRange.Start.HasValue ? " AND o.CreatedAt>=@StartDate AND o.CreatedAt<@EndDate" : string.Empty) + ";";
            await using (var command = new SqlCommand(overdueSql, connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                AddDateRange(command, dateRange);
                data.OverduePayments = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }

            var orderSql = @"SELECT TOP (500) o.PrintOrderId,o.TicketNumber,o.ClientId,o.MaterialId,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
ISNULL(m.MaterialName,N'') AS MaterialType,o.ProductCategory,o.Quantity,o.ArtworkNotes,o.Status,o.Subtotal,o.DiscountAmount,o.TotalAmount,
CASE WHEN ISNULL(p.Paid,0)>=ISNULL(p.NetTotal,o.TotalAmount) THEN N'Paid' WHEN ISNULL(p.Paid,0)>0 THEN N'Partial' ELSE N'Unpaid' END AS PaymentStatus,
o.DueDate,o.CreatedAt,o.WidthInches,o.HeightInches,p.LastPaidAt
FROM dbo.PrintOrders AS o LEFT JOIN dbo.Clients AS c ON c.ClientId=o.ClientId LEFT JOIN dbo.Materials AS m ON m.MaterialId=o.MaterialId
OUTER APPLY (SELECT SUM(CASE WHEN " + invoiceStatusFilter + @" THEN AmountPaid ELSE 0 END) AS Paid,MAX(CASE WHEN " + invoiceStatusFilter + @" THEN NetTotal END) AS NetTotal,MAX(CASE WHEN " + invoiceStatusFilter + @" THEN PaidAt END) AS LastPaidAt FROM dbo.PaymentTransactions WHERE PrintOrderId=o.PrintOrderId) AS p
 WHERE o.BranchId=@BranchId AND o.Status NOT LIKE N'Archived|%'" + (dateRange.Start.HasValue ? " AND o.CreatedAt>=@StartDate AND o.CreatedAt<@EndDate" : string.Empty) + " ORDER BY o.CreatedAt DESC;";
            await using (var command = new SqlCommand(orderSql, connection))
            {
                command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
                AddDateRange(command, dateRange);
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    data.Orders.Add(new DashboardOrder
                    {
                        PrintOrderId = reader.GetInt32(0), TicketNumber = Text(reader, 1), ClientId = reader.GetInt32(2), MaterialId = reader.GetInt32(3),
                        ClientName = Text(reader, 4), MaterialType = Text(reader, 5), ProductCategory = Text(reader, 6), Quantity = reader.GetInt32(7),
                        ArtworkNotes = Text(reader, 8), Status = Text(reader, 9), Subtotal = reader.GetDecimal(10), DiscountAmount = reader.GetDecimal(11), TotalAmount = reader.GetDecimal(12),
                        PaymentStatus = Text(reader, 13), DueDate = NullableDate(reader, 14), CreatedAt = NullableDate(reader, 15), WidthInches = reader.GetDecimal(16), HeightInches = reader.GetDecimal(17), LastPaidAt = NullableDate(reader, 18)
                    });
                }
            }

            }

            const string activitySql = @"SELECT TOP (3) ActivityTitle,ActivityDetail,ActivityAt FROM (
SELECT N'Payment received' AS ActivityTitle,CONCAT(c.FullName,CASE WHEN p.InvoiceNumber IS NULL OR p.InvoiceNumber=N'' THEN N'' ELSE N' · '+p.InvoiceNumber END) AS ActivityDetail,p.PaidAt AS ActivityAt FROM dbo.PaymentTransactions AS p INNER JOIN dbo.PrintOrders AS o ON o.PrintOrderId=p.PrintOrderId INNER JOIN (SELECT ClientId,LTRIM(RTRIM(CONCAT(FirstName,N' ',NULLIF(MiddleName,N''),N' ',LastName))) AS FullName FROM dbo.Clients) AS c ON c.ClientId=o.ClientId WHERE o.BranchId=@BranchId
UNION ALL SELECT N'Print order created',CONCAT(LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))),CASE WHEN o.TicketNumber IS NULL OR o.TicketNumber=N'' THEN N'' ELSE N' · '+o.TicketNumber END),o.CreatedAt FROM dbo.PrintOrders AS o LEFT JOIN dbo.Clients AS c ON c.ClientId=o.ClientId WHERE o.BranchId=@BranchId
UNION ALL SELECT N'New inquiry received',CONCAT(LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))),CASE WHEN e.ProductCategory IS NULL OR e.ProductCategory=N'' THEN N'' ELSE N' · '+e.ProductCategory END),e.CreatedAt FROM dbo.Enquiries AS e LEFT JOIN dbo.Clients AS c ON c.ClientId=e.ClientId WHERE e.BranchId=@BranchId
) AS recent WHERE ActivityAt IS NOT NULL ORDER BY ActivityAt DESC;";
            await using (var command = new SqlCommand(activitySql, connection))
            {
            command.Parameters.Add("@BranchId", System.Data.SqlDbType.Int).Value = actor.BranchId;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                    data.Activities.Add(new DashboardActivity { Title = Text(reader, 0), Detail = Text(reader, 1), When = reader.GetDateTime(2) });
            }
            }

            return Ok(data);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Dashboard service operation failed", detail: exception.Message);
        }
    }

    private async Task<SqlConnection> OpenTenantConnectionAsync(CancellationToken cancellationToken)
    {
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var header = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(header) && (!int.TryParse(header, out companyId) || companyId <= 0))
            throw new InvalidOperationException("X-Company-Id must be a positive integer.");
        var tenant = DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId);
        var connection = new SqlConnection(tenant);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task<bool> HasColumnAsync(SqlConnection connection, string table, string column, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT CASE WHEN COL_LENGTH(@ObjectName,@ColumnName) IS NULL THEN 0 ELSE 1 END;", connection);
        command.Parameters.AddWithValue("@ObjectName", "dbo." + table);
        command.Parameters.AddWithValue("@ColumnName", column);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 1;
    }

    private static string Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;
    private static DateTime? NullableDate(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);

    private static void AddDateRange(SqlCommand command, DashboardDateRange range)
    {
        if (!range.Start.HasValue || !range.End.HasValue) return;
        command.Parameters.AddWithValue("@StartDate", range.Start.Value);
        command.Parameters.AddWithValue("@EndDate", range.End.Value);
    }
}

internal sealed class DashboardDateRange
{
    private DashboardDateRange(DateTime? start, DateTime? end) { Start = start; End = end; }
    public DateTime? Start { get; }
    public DateTime? End { get; }
    public bool Contains(DateTime value) => !Start.HasValue || End.HasValue && value >= Start.Value && value < End.Value;

    public static bool TryFor(string period, out DashboardDateRange range)
    {
        var today = DateTime.Today;
        switch ((period ?? string.Empty).Trim())
        {
            case "Today": range = new DashboardDateRange(today, today.AddDays(1)); return true;
            case "Last 7 Days": range = new DashboardDateRange(today.AddDays(-6), today.AddDays(1)); return true;
            case "This Month": range = new DashboardDateRange(new DateTime(today.Year, today.Month, 1), new DateTime(today.Year, today.Month, 1).AddMonths(1)); return true;
            case "All Time": range = new DashboardDateRange(null, null); return true;
            default: range = new DashboardDateRange(null, null); return false;
        }
    }

    public static bool TryForDates(DateTime? fromDate, DateTime? toDate, out DashboardDateRange range)
    {
        if (!fromDate.HasValue || !toDate.HasValue || fromDate.Value.Date > toDate.Value.Date || toDate.Value.Date >= DateTime.MaxValue.Date)
        {
            range = new DashboardDateRange(null, null);
            return false;
        }

        range = new DashboardDateRange(fromDate.Value.Date, toDate.Value.Date.AddDays(1));
        return true;
    }
}

public sealed class DashboardResponse
{
    public int ActiveTickets { get; set; }
    public int QueuedTickets { get; set; }
    public int PrintingTickets { get; set; }
    public int PendingPayments { get; set; }
    public int OverduePayments { get; set; }
    public int ReadyForPickup { get; set; }
    public decimal TodaysRevenue { get; set; }
    public int PendingEnquiryCount { get; set; }
    public int OpenComplaintCount { get; set; }
    public int TotalClients { get; set; }
    public int ActiveClients { get; set; }
    public int NewClients { get; set; }
    public int ActiveClientsInRange { get; set; }
    public int OpenFeedbackCount { get; set; }
    public int TotalFeedbackCount { get; set; }
    public List<DashboardOrder> Orders { get; set; } = new();
    public List<DashboardActivity> Activities { get; set; } = new();
}

public sealed class DashboardOrder
{
    public int PrintOrderId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int MaterialId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string MaterialType { get; set; } = string.Empty;
    public string ProductCategory { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string ArtworkNotes { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastPaidAt { get; set; }
    public decimal WidthInches { get; set; }
    public decimal HeightInches { get; set; }
}

public sealed class DashboardActivity
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public DateTime When { get; set; }
}

