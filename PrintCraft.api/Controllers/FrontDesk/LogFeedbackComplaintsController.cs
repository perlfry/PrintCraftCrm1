using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.FrontDesk;

[ApiController]
[Route("api/frontdesk/feedback-complaints")]
public sealed class LogFeedbackComplaintsController : ControllerBase
{
    private readonly string masterConnectionString;
    private readonly IConfiguration configuration;

    public LogFeedbackComplaintsController(IConfiguration configuration)
    {
        this.configuration = configuration;
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    [HttpGet("cases")]
    public async Task<IActionResult> GetCases([FromQuery] string? search, [FromQuery] string? type, [FromQuery] string? tab, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            var activeTab = NormalizeTab(tab);
            var caseType = NormalizeTypeFilter(type);
            const string sql = @"SELECT f.FeedbackId,f.ClientId,f.PrintOrderId,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
ISNULL(c.CompanyName,N'') AS CompanyName,ISNULL(c.EmailAddress,N'') AS EmailAddress,
ISNULL(f.TicketNumber,N'') AS TicketNumber,f.Type,f.Subject,f.Message,f.ResolutionStatus,
f.CreatedAt,ISNULL(f.IsArchived,0) AS IsArchived,ISNULL(f.ResolutionNotes,N'') AS ResolutionNotes
FROM dbo.FeedbackComplaints AS f LEFT JOIN dbo.Clients AS c ON c.ClientId=f.ClientId
 WHERE f.BranchId=@BranchId AND (@Type=N'' OR f.Type=@Type)
AND (@Search=N'' OR LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) LIKE @SearchPattern
OR f.TicketNumber LIKE @SearchPattern OR f.Type LIKE @SearchPattern OR f.ResolutionStatus LIKE @SearchPattern
OR f.Message LIKE @SearchPattern)
AND ((@Tab=N'Archived' AND ISNULL(f.IsArchived,0)=1)
OR (@Tab=N'Open' AND ISNULL(f.IsArchived,0)=0 AND f.ResolutionStatus<>N'Resolved')
OR (@Tab=N'Resolved' AND ISNULL(f.IsArchived,0)=0 AND f.ResolutionStatus=N'Resolved')
OR (@Tab=N'All feedback' AND ISNULL(f.IsArchived,0)=0))
ORDER BY f.CreatedAt DESC;";
            var cases = new List<FeedbackCaseRecord>();
            await using (var command = new SqlCommand(sql, connection))
            {
                var term = search?.Trim() ?? string.Empty;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                command.Parameters.Add("@Type", SqlDbType.NVarChar, 30).Value = caseType;
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = term;
                command.Parameters.Add("@SearchPattern", SqlDbType.NVarChar, 302).Value = term.Length == 0 ? string.Empty : "%" + term + "%";
                command.Parameters.Add("@Tab", SqlDbType.NVarChar, 20).Value = activeTab;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken)) cases.Add(ReadCase(reader));
            }

            int archivedCount;
            await using (var command = new SqlCommand("SELECT COUNT(1) FROM dbo.FeedbackComplaints WHERE BranchId=@BranchId AND ISNULL(IsArchived,0)=1;", connection))
            {
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                archivedCount = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }
            return Ok(new FeedbackInboxResponse { Cases = cases, ArchivedCount = archivedCount });
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Feedback cases could not be loaded", detail: exception.Message);
        }
    }

    [HttpGet("options")]
    public async Task<IActionResult> GetOptions(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            var response = new FeedbackOptionsResponse();
            const string clientsSql = @"SELECT c.ClientId,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS DisplayName,
ISNULL(c.EmailAddress,N'') AS EmailAddress FROM dbo.Clients AS c ORDER BY c.FirstName,c.LastName;";
            await using (var command = new SqlCommand(clientsSql, connection))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) response.Clients.Add(new FeedbackClientOption { ClientId = reader.GetInt32(0), DisplayName = Text(reader, 1), EmailAddress = Text(reader, 2) });

            const string ordersSql = @"SELECT o.PrintOrderId,o.ClientId,o.TicketNumber,ISNULL(o.IsArchived,0) AS IsArchived
FROM dbo.PrintOrders AS o WHERE o.BranchId=@BranchId ORDER BY o.CreatedAt DESC;";
            await using (var command = new SqlCommand(ordersSql, connection))
            {
            command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) response.Orders.Add(new FeedbackOrderOption { PrintOrderId = reader.GetInt32(0), ClientId = reader.GetInt32(1), TicketNumber = Text(reader, 2), IsArchived = reader.GetBoolean(3) });
            }
            return Ok(response);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Feedback form options could not be loaded", detail: exception.Message);
        }
    }

    [HttpPost("cases")]
    public async Task<IActionResult> CreateCase([FromBody] FeedbackCreateRequest? request, CancellationToken cancellationToken)
    {
        var validation = ValidateCase(request?.ClientId ?? 0, request?.PrintOrderId ?? 0, request?.Type, request?.Subject, request?.Message, request?.ResolutionStatus, request?.StaffUserId ?? 0);
        if (validation != null) return BadRequest(new FeedbackApiError { Error = validation });
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await GetActorAsync(connection, request!.StaffUserId, cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            try
            {
                var order = await GetOrderAsync(connection, (SqlTransaction)transaction, request.PrintOrderId, actor.BranchId, cancellationToken);
                if (order == null || order.ClientId != request.ClientId) return BadRequest(new FeedbackApiError { Error = "Select a print order belonging to the selected customer." });
                if (await HasDuplicateOpenCaseAsync(connection, (SqlTransaction)transaction, request.ClientId, order.TicketNumber, request.Type!, request.Subject!, 0, actor.BranchId, cancellationToken))
                    return Conflict(new FeedbackApiError { Error = "An open case with this client, order, type, and subject already exists." });

                const string insert = @"INSERT dbo.FeedbackComplaints (TicketNumber,ClientId,PrintOrderId,BranchId,Type,Subject,Message,ResolutionStatus,CreatedAt)
OUTPUT INSERTED.FeedbackId VALUES (@Ticket,@Client,@Order,COALESCE((SELECT TOP (1) BranchId FROM dbo.PrintOrders WHERE PrintOrderId=@Order),(SELECT TOP (1) BranchId FROM dbo.Branches WHERE BranchCode=N'MAIN')),@Type,@Subject,@Message,@Status,SYSUTCDATETIME());";
                int feedbackId;
                await using (var command = new SqlCommand(insert, connection, (SqlTransaction)transaction))
                {
                    AddCaseParameters(command, request.Type!, request.Subject!, request.Message!, request.ResolutionStatus!);
                    command.Parameters.Add("@Ticket", SqlDbType.NVarChar, 50).Value = order.TicketNumber;
                    command.Parameters.Add("@Client", SqlDbType.Int).Value = request.ClientId;
                    command.Parameters.Add("@Order", SqlDbType.Int).Value = request.PrintOrderId;
                    feedbackId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
                }
                await WriteAuditAsync(connection, (SqlTransaction)transaction, actor, "Feedback & Complaints", "Feedback case created", "FeedbackId=" + feedbackId.ToString(CultureInfo.InvariantCulture) + "; ClientId=" + request.ClientId.ToString(CultureInfo.InvariantCulture) + "; Ticket=" + order.TicketNumber, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Ok(new FeedbackMutationResponse { FeedbackId = feedbackId });
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Feedback case could not be created", detail: exception.Message);
        }
    }

    [HttpPut("cases/{feedbackId:int}")]
    public async Task<IActionResult> UpdateCase(int feedbackId, [FromBody] FeedbackUpdateRequest? request, CancellationToken cancellationToken)
    {
        var validation = ValidateCase(1, 1, request?.Type, request?.Subject, request?.Message, request?.ResolutionStatus, request?.StaffUserId ?? 0);
        if (validation != null) return BadRequest(new FeedbackApiError { Error = validation });
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await GetActorAsync(connection, request!.StaffUserId, cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            try
            {
                const string update = @"UPDATE dbo.FeedbackComplaints SET Type=@Type,Subject=@Subject,Message=@Message,ResolutionStatus=@Status
WHERE FeedbackId=@Id AND BranchId=@BranchId AND ISNULL(IsArchived,0)=0;";
                await using var command = new SqlCommand(update, connection, (SqlTransaction)transaction);
                AddCaseParameters(command, request.Type!, request.Subject!, request.Message!, request.ResolutionStatus!);
                command.Parameters.Add("@Id", SqlDbType.Int).Value = feedbackId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return NotFound(new FeedbackApiError { Error = "The feedback case no longer exists or is archived." });
                }
                await WriteAuditAsync(connection, (SqlTransaction)transaction, actor, "Feedback & Complaints", "Feedback case updated", "FeedbackId=" + feedbackId.ToString(CultureInfo.InvariantCulture) + "; Status=" + request.ResolutionStatus, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Ok(new FeedbackMutationResponse { FeedbackId = feedbackId });
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Feedback case could not be updated", detail: exception.Message);
        }
    }

    [HttpPost("cases/{feedbackId:int}/notes")]
    public async Task<IActionResult> AddNote(int feedbackId, [FromBody] FeedbackNoteRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || request.StaffUserId <= 0 || string.IsNullOrWhiteSpace(request.Note) || request.Note.Trim().Length > 1000)
            return BadRequest(new FeedbackApiError { Error = "A staff user and resolution note of no more than 1000 characters are required." });
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await GetActorAsync(connection, request.StaffUserId, cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            try
            {
                var note = DateTime.Now.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture) + " · " + actor.DisplayName + ": " + request.Note.Trim();
                const string update = @"UPDATE dbo.FeedbackComplaints SET
ResolutionNotes=CASE WHEN ISNULL(ResolutionNotes,N'')=N'' THEN @Note ELSE ResolutionNotes+CHAR(10)+@Note END,
ResolutionStatus=CASE WHEN ResolutionStatus=N'Resolved' THEN ResolutionStatus ELSE N'In Progress' END
WHERE FeedbackId=@Id AND BranchId=@BranchId AND ISNULL(IsArchived,0)=0;";
                await using (var command = new SqlCommand(update, connection, (SqlTransaction)transaction))
                {
                    command.Parameters.Add("@Note", SqlDbType.NVarChar, 1100).Value = note;
                    command.Parameters.Add("@Id", SqlDbType.Int).Value = feedbackId;
                    command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                    if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return NotFound(new FeedbackApiError { Error = "The feedback case no longer exists or is archived." });
                    }
                }
                await WriteAuditAsync(connection, (SqlTransaction)transaction, actor, "Feedback & Complaints", "Resolution note added", "FeedbackId=" + feedbackId.ToString(CultureInfo.InvariantCulture), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Ok(new FeedbackMutationResponse { FeedbackId = feedbackId });
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Resolution note could not be added", detail: exception.Message);
        }
    }

    [HttpPut("cases/{feedbackId:int}/archive")]
    public async Task<IActionResult> SetArchived(int feedbackId, [FromBody] FeedbackArchiveRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || request.StaffUserId <= 0) return BadRequest(new FeedbackApiError { Error = "A staff user is required." });
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await GetActorAsync(connection, request.StaffUserId, cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            try
            {
                await using var command = new SqlCommand("UPDATE dbo.FeedbackComplaints SET IsArchived=@Archived WHERE FeedbackId=@Id AND BranchId=@BranchId;", connection, (SqlTransaction)transaction);
                command.Parameters.Add("@Archived", SqlDbType.Bit).Value = request.Archived;
                command.Parameters.Add("@Id", SqlDbType.Int).Value = feedbackId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return NotFound(new FeedbackApiError { Error = "The feedback case no longer exists." });
                }
                var action = request.Archived ? "Feedback case archived" : "Feedback case restored";
                await WriteAuditAsync(connection, (SqlTransaction)transaction, actor, "Feedback & Complaints", action, "FeedbackId=" + feedbackId.ToString(CultureInfo.InvariantCulture), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Ok(new FeedbackMutationResponse { FeedbackId = feedbackId });
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Feedback case could not be archived or restored", detail: exception.Message);
        }
    }

    [HttpPost("cases/{feedbackId:int}/email")]
    public async Task<IActionResult> SendCaseEmail(int feedbackId, [FromBody] FeedbackEmailRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || request.StaffUserId <= 0 || string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new FeedbackApiError { Error = "A staff user, email subject, and message are required." });
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await GetActorAsync(connection, request.StaffUserId, cancellationToken);
            const string sql = @"SELECT f.PrintOrderId,f.TicketNumber,f.Subject,f.ResolutionStatus,c.ClientId,
ISNULL(c.EmailAddress,N'') AS EmailAddress,ISNULL(f.IsArchived,0) AS IsArchived
FROM dbo.FeedbackComplaints AS f INNER JOIN dbo.Clients AS c ON c.ClientId=f.ClientId WHERE f.FeedbackId=@Id AND f.BranchId=@BranchId;";
            int orderId;
            int clientId;
            string email;
            string ticket;
            bool archived;
            await using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = feedbackId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return NotFound(new FeedbackApiError { Error = "The feedback case no longer exists." });
                orderId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                ticket = Text(reader, 1);
                clientId = reader.GetInt32(4);
                email = Text(reader, 5);
                archived = reader.GetBoolean(6);
            }
            if (archived) return BadRequest(new FeedbackApiError { Error = "Archived cases cannot send customer email." });
            if (orderId <= 0 || string.IsNullOrWhiteSpace(email)) return BadRequest(new FeedbackApiError { Error = "This case needs a linked print order and customer email address before an email can be sent." });
            var result = await DeliverAndLogEmailAsync(connection, orderId, clientId, ticket, email, request.Subject, request.Message, actor, cancellationToken);
            return Ok(result);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Feedback email could not be processed", detail: exception.Message);
        }
    }

    [HttpPost("emails")]
    public async Task<IActionResult> SendCustomerEmail([FromBody] CustomerEmailRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || request.StaffUserId <= 0 || request.PrintOrderId <= 0 || string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new FeedbackApiError { Error = "Select an order and enter an email subject and message." });
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await GetActorAsync(connection, request.StaffUserId, cancellationToken);
            var order = await GetOrderAsync(connection, null, request.PrintOrderId, actor.BranchId, cancellationToken);
            if (order == null || order.IsArchived) return BadRequest(new FeedbackApiError { Error = "The selected print order is no longer available." });
            const string emailSql = "SELECT ISNULL(EmailAddress,N'') FROM dbo.Clients WHERE ClientId=@Id;";
            string email;
            await using (var command = new SqlCommand(emailSql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = order.ClientId;
                email = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? string.Empty;
            }
            if (string.IsNullOrWhiteSpace(email)) return BadRequest(new FeedbackApiError { Error = "The selected customer does not have an email address." });
            var result = await DeliverAndLogEmailAsync(connection, order.PrintOrderId, order.ClientId, order.TicketNumber, email, request.Subject, request.Message, actor, cancellationToken);
            return Ok(result);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Customer email could not be processed", detail: exception.Message);
        }
    }

    private async Task<EmailMutationResponse> DeliverAndLogEmailAsync(SqlConnection connection, int orderId, int clientId, string ticket, string recipient, string subject, string message, StaffActor actor, CancellationToken cancellationToken)
    {
        if (!Regex.IsMatch(recipient.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$")) throw new InvalidOperationException("The customer email address is invalid.");
        if (subject.Trim().Length > 200 || message.Trim().Length > 1000) throw new InvalidOperationException("The email subject or message exceeds the supported length.");
        var delivered = await TrySendEmailAsync(recipient.Trim(), subject.Trim(), message.Trim(), cancellationToken);
        var status = delivered ? "Sent" : "Logged (Offline/Demo)";
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            const string insert = @"INSERT dbo.CustomerNotifications (ClientId,ReferenceCode,TicketNumber,ClientName,Channel,RecipientEmail,Subject,Message,DeliveryStatus,SentBy,SentAt)
SELECT @ClientId,@Ticket,@Ticket,@ClientName,N'Email',@Email,@Subject,@Message,@DeliveryStatus,@SentBy,SYSUTCDATETIME();";
            await using (var command = new SqlCommand(insert, connection, (SqlTransaction)transaction))
            {
                command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
                command.Parameters.Add("@Ticket", SqlDbType.NVarChar, 50).Value = ticket;
                command.Parameters.Add("@ClientName", SqlDbType.NVarChar, 250).Value = actor.DisplayName;
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = recipient.Trim();
                command.Parameters.Add("@Subject", SqlDbType.NVarChar, 200).Value = subject.Trim();
                command.Parameters.Add("@Message", SqlDbType.NVarChar, 1000).Value = message.Trim();
                command.Parameters.Add("@DeliveryStatus", SqlDbType.NVarChar, 50).Value = status;
                command.Parameters.Add("@SentBy", SqlDbType.NVarChar, 100).Value = actor.Username;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await WriteAuditAsync(connection, (SqlTransaction)transaction, actor, "Customer Notifications", "Customer Email", "Ticket " + ticket + "; recipient " + recipient.Trim() + "; subject " + subject.Trim() + "; delivery " + status + "; customer log recorded", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        return new EmailMutationResponse { Delivered = delivered, DeliveryStatus = status, RecipientEmail = recipient.Trim() };
    }

    private async Task<bool> TrySendEmailAsync(string recipient, string subject, string message, CancellationToken cancellationToken)
    {
        var host = configuration["SmtpHost"] ?? "smtp.gmail.com";
        var portValue = configuration["SmtpPort"] ?? "587";
        if (!int.TryParse(portValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) || port < 1 || port > 65535)
            throw new InvalidOperationException("SmtpPort must be a valid TCP port number.");
        var user = configuration["SmtpUser"] ?? string.Empty;
        var password = configuration["SmtpPass"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password)) return false;
        try
        {
            using var mail = new MailMessage(new MailAddress(user.Trim()), new MailAddress(recipient));
            mail.Subject = subject;
            mail.Body = message;
            using var client = new SmtpClient(host, port) { EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network, UseDefaultCredentials = false, Credentials = new NetworkCredential(user, password) };
            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(mail);
            return true;
        }
        catch (SmtpException)
        {
            return false;
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("The SMTP sender address is invalid.", exception);
        }
    }

    private async Task<SqlConnection> OpenTenantConnectionAsync(CancellationToken cancellationToken)
    {
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var header = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(header) && (!int.TryParse(header, NumberStyles.Integer, CultureInfo.InvariantCulture, out companyId) || companyId <= 0))
            throw new InvalidOperationException("X-Company-Id must be a positive integer.");
        var connection = new SqlConnection(DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId));
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static string? ValidateCase(int clientId, int printOrderId, string? type, string? subject, string? message, string? status, int staffUserId)
    {
        if (staffUserId <= 0) return "A valid staff user is required.";
        if (clientId <= 0 || printOrderId <= 0) return "Select a customer and linked print order.";
        if (type != "Feedback" && type != "Complaint") return "Select a valid case type.";
        if (string.IsNullOrWhiteSpace(subject) || subject.Trim().Length > 150) return "Enter a case subject of no more than 150 characters.";
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length > 1000) return "Enter a customer message of no more than 1000 characters.";
        if (status != "Pending" && status != "In Progress" && status != "Resolved") return "Select a valid resolution status.";
        return null;
    }

    private static string NormalizeTab(string? tab) => tab == "Resolved" || tab == "All feedback" || tab == "Archived" ? tab : "Open";
    private static string NormalizeTypeFilter(string? type) => type == "Complaint" || type == "Feedback" ? type : string.Empty;

    private static async Task<StaffActor> GetActorAsync(SqlConnection connection, int staffUserId, CancellationToken cancellationToken)
    {
        if (staffUserId <= 0) throw new InvalidOperationException("A valid staff user is required.");
        const string sql = @"SELECT s.Username,s.RoleName,LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))),u.BranchId
FROM dbo.StaffUsers AS s INNER JOIN dbo.Users u ON u.Username=s.Username
INNER JOIN dbo.Branches b ON b.BranchId=u.BranchId
WHERE s.StaffUserId=@StaffUserId AND s.IsActive=1 AND u.IsActive=1 AND b.Status=N'Active'
AND s.RoleName IN(N'Front Desk',N'FrontDesk') AND u.Role IN(N'Front Desk',N'FrontDesk');";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StaffUserId", SqlDbType.Int).Value = staffUserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("The staff account is no longer active or has no active branch assignment.");
        return new StaffActor(staffUserId, Text(reader, 0), Text(reader, 1), Text(reader, 2), reader.GetInt32(3));
    }

    private static async Task<FeedbackOrderOption?> GetOrderAsync(SqlConnection connection, SqlTransaction? transaction, int printOrderId, int branchId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT PrintOrderId,ClientId,TicketNumber,ISNULL(IsArchived,0) FROM dbo.PrintOrders WHERE PrintOrderId=@Id AND BranchId=@BranchId;";
        await using var command = transaction == null ? new SqlCommand(sql, connection) : new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = printOrderId;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? new FeedbackOrderOption { PrintOrderId = reader.GetInt32(0), ClientId = reader.GetInt32(1), TicketNumber = Text(reader, 2), IsArchived = reader.GetBoolean(3) } : null;
    }

    private static async Task<bool> HasDuplicateOpenCaseAsync(SqlConnection connection, SqlTransaction transaction, int clientId, string ticket, string type, string subject, int ignoredFeedbackId, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT TOP (1) 1 FROM dbo.FeedbackComplaints WHERE BranchId=@BranchId AND ClientId=@ClientId AND TicketNumber=@Ticket
AND Type=@Type AND LTRIM(RTRIM(Subject))=@Subject AND FeedbackId<>@IgnoredId
AND ISNULL(IsArchived,0)=0 AND ResolutionStatus<>N'Resolved';";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
        command.Parameters.Add("@Ticket", SqlDbType.NVarChar, 50).Value = ticket;
        command.Parameters.Add("@Type", SqlDbType.NVarChar, 30).Value = type;
        command.Parameters.Add("@Subject", SqlDbType.NVarChar, 150).Value = subject.Trim();
        command.Parameters.Add("@IgnoredId", SqlDbType.Int).Value = ignoredFeedbackId;
        return await command.ExecuteScalarAsync(cancellationToken) != null;
    }

    private static void AddCaseParameters(SqlCommand command, string type, string subject, string message, string status)
    {
        command.Parameters.Add("@Type", SqlDbType.NVarChar, 30).Value = type;
        command.Parameters.Add("@Subject", SqlDbType.NVarChar, 150).Value = subject.Trim();
        command.Parameters.Add("@Message", SqlDbType.NVarChar, 1000).Value = message.Trim();
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = status;
    }

    private static async Task WriteAuditAsync(SqlConnection connection, SqlTransaction transaction, StaffActor actor, string module, string action, string details, CancellationToken cancellationToken)
    {
        await AuditLogger.LogAsync(connection, transaction, null, actor.BranchId, string.IsNullOrWhiteSpace(actor.Role) ? "Front Desk" : actor.Role, string.IsNullOrWhiteSpace(actor.Username) ? "frontdesk" : actor.Username, module, action, details, cancellationToken);
    }

    private static FeedbackCaseRecord ReadCase(SqlDataReader reader) => new()
    {
        FeedbackId = reader.GetInt32(0), ClientId = reader.GetInt32(1), PrintOrderId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
        ClientName = Text(reader, 3), CompanyName = Text(reader, 4), EmailAddress = Text(reader, 5), TicketNumber = Text(reader, 6),
        Type = Text(reader, 7), Subject = Text(reader, 8), Message = Text(reader, 9), ResolutionStatus = Text(reader, 10),
        CreatedAt = reader.IsDBNull(11) ? null : reader.GetDateTime(11), IsArchived = reader.GetBoolean(12), ResolutionNotes = Text(reader, 13)
    };

    private static string Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;

    private sealed record StaffActor(int StaffUserId, string Username, string Role, string DisplayName, int BranchId);

    public sealed class FeedbackInboxResponse
    {
        public List<FeedbackCaseRecord> Cases { get; set; } = new();
        public int ArchivedCount { get; set; }
    }

    public sealed class FeedbackCaseRecord
    {
        public int FeedbackId { get; set; }
        public int ClientId { get; set; }
        public int PrintOrderId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public string TicketNumber { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string ResolutionStatus { get; set; } = string.Empty;
        public DateTime? CreatedAt { get; set; }
        public bool IsArchived { get; set; }
        public string ResolutionNotes { get; set; } = string.Empty;
    }

    public sealed class FeedbackClientOption
    {
        public int ClientId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
    }

    public sealed class FeedbackOrderOption
    {
        public int PrintOrderId { get; set; }
        public int ClientId { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public bool IsArchived { get; set; }
    }

    public sealed class FeedbackOptionsResponse
    {
        public List<FeedbackClientOption> Clients { get; set; } = new();
        public List<FeedbackOrderOption> Orders { get; set; } = new();
    }

    public sealed class FeedbackCreateRequest
    {
        public int StaffUserId { get; set; }
        public int ClientId { get; set; }
        public int PrintOrderId { get; set; }
        public string? Type { get; set; }
        public string? Subject { get; set; }
        public string? Message { get; set; }
        public string? ResolutionStatus { get; set; }
    }

    public sealed class FeedbackUpdateRequest
    {
        public int StaffUserId { get; set; }
        public string? Type { get; set; }
        public string? Subject { get; set; }
        public string? Message { get; set; }
        public string? ResolutionStatus { get; set; }
    }

    public sealed class FeedbackNoteRequest
    {
        public int StaffUserId { get; set; }
        public string? Note { get; set; }
    }

    public sealed class FeedbackArchiveRequest
    {
        public int StaffUserId { get; set; }
        public bool Archived { get; set; }
    }

    public sealed class FeedbackEmailRequest
    {
        public int StaffUserId { get; set; }
        public string? Subject { get; set; }
        public string? Message { get; set; }
    }

    public sealed class CustomerEmailRequest
    {
        public int StaffUserId { get; set; }
        public int PrintOrderId { get; set; }
        public string? Subject { get; set; }
        public string? Message { get; set; }
    }

    public sealed class FeedbackMutationResponse
    {
        public int FeedbackId { get; set; }
    }

    public sealed class EmailMutationResponse
    {
        public bool Delivered { get; set; }
        public string DeliveryStatus { get; set; } = string.Empty;
        public string RecipientEmail { get; set; } = string.Empty;
    }

    public sealed class FeedbackApiError
    {
        public string Error { get; set; } = string.Empty;
    }
}
