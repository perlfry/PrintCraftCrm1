using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.Production;

public abstract class ProductionControllerBase : ControllerBase
{
    private readonly IConfiguration configuration;
    private readonly string masterConnectionString;

    protected ProductionControllerBase(IConfiguration configuration)
    {
        this.configuration = configuration;
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    [NonAction]
    public async Task<IActionResult> GetDashboard([FromQuery] int staffUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await ReadProductionStaffAsync(connection, null, staffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required.");
            var branchId = await ReadBranchIdAsync(connection, null, staffUserId, cancellationToken);
            var tickets = await ReadTicketsAsync(connection, branchId, cancellationToken);
            var equipment = await ReadEquipmentAsync(connection, branchId, cancellationToken);
            return Ok(new ProductionDashboardResponse { Tickets = tickets, Equipment = equipment });
        }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "The production dashboard could not be loaded. " + exception.Message); }
    }

    [NonAction]
    public async Task<IActionResult> GetTickets([FromQuery] int staffUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            if (await ReadProductionStaffAsync(connection, null, staffUserId, cancellationToken) == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required.");
            return Ok(await ReadTicketsAsync(connection, await ReadBranchIdAsync(connection, null, staffUserId, cancellationToken), cancellationToken));
        }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "Production tickets could not be loaded. " + exception.Message); }
    }

    [NonAction]
    public async Task<IActionResult> GetEquipment([FromQuery] int staffUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            if (await ReadProductionStaffAsync(connection, null, staffUserId, cancellationToken) == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required.");
            return Ok(await ReadEquipmentAsync(connection, await ReadBranchIdAsync(connection, null, staffUserId, cancellationToken), cancellationToken));
        }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "Production equipment could not be loaded. " + exception.Message); }
    }

    [NonAction]
    public async Task<IActionResult> UpdateEquipment(int equipmentId, [FromBody] UpdateProductionEquipmentRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return ApiError(StatusCodes.Status400BadRequest, "A machine status update is required.");
        var status = request.Status?.Trim();
        var maintenanceNote = request.DowntimeReason?.Trim() ?? string.Empty;
        if (equipmentId <= 0 || (status != "Operational" && status != "Maintenance"))
            return ApiError(StatusCodes.Status400BadRequest, "Choose Operational or Maintenance for the selected machine.");
        if (status == "Maintenance" && string.IsNullOrWhiteSpace(maintenanceNote))
            return ApiError(StatusCodes.Status400BadRequest, "Enter a maintenance note before changing the machine status.");
        if (maintenanceNote.Length > 250)
            return ApiError(StatusCodes.Status400BadRequest, "Maintenance notes must not exceed 250 characters.");
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var actor = await ReadProductionStaffAsync(connection, transaction, request.StaffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required to update machine status.");
            var branchId = await ReadBranchIdAsync(connection, transaction, request.StaffUserId, cancellationToken);
            string machineName;
            await using (var machine = new SqlCommand("SELECT MachineName FROM dbo.Equipment WITH (UPDLOCK,HOLDLOCK) WHERE EquipmentId=@EquipmentId AND BranchId=@BranchId;", connection, transaction))
            {
                machine.Parameters.Add("@EquipmentId", SqlDbType.Int).Value = equipmentId;
                machine.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                var name = await machine.ExecuteScalarAsync(cancellationToken);
                if (name == null || name == DBNull.Value) return ApiError(StatusCodes.Status404NotFound, "The selected machine is not assigned to this branch.");
                machineName = Convert.ToString(name, CultureInfo.InvariantCulture) ?? string.Empty;
            }
            if (status == "Maintenance")
            {
                await using var activeJobs = new SqlCommand("SELECT COUNT(1) FROM dbo.PrintOrders WITH (UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(AssignedEquipment,N''),EquipmentName)))=LTRIM(RTRIM(@Machine)) AND ProductionStatus IN (N'Queued',N'Printing') AND ISNULL(IsArchived,0)=0;", connection, transaction);
                activeJobs.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                activeJobs.Parameters.Add("@Machine", SqlDbType.NVarChar, 100).Value = machineName;
                if (Convert.ToInt32(await activeJobs.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0)
                    return ApiError(StatusCodes.Status409Conflict, "Move active tickets off this machine before setting it to Maintenance.");
            }
            await using (var update = new SqlCommand("UPDATE dbo.Equipment SET Status=@Status,DowntimeReason=@Reason,UpdatedAt=SYSUTCDATETIME() WHERE EquipmentId=@EquipmentId AND BranchId=@BranchId;", connection, transaction))
            {
                update.Parameters.Add("@Status", SqlDbType.NVarChar, 40).Value = status;
                update.Parameters.Add("@Reason", SqlDbType.NVarChar, 250).Value = status == "Maintenance" ? maintenanceNote : (object)DBNull.Value;
                update.Parameters.Add("@EquipmentId", SqlDbType.Int).Value = equipmentId;
                update.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) return ApiError(StatusCodes.Status404NotFound, "The selected machine is no longer available.");
            }
            await InsertAuditAsync(connection, transaction, actor, "Machine status updated", "Machine=" + machineName + "; Status=" + status + (status == "Maintenance" ? "; Note=" + maintenanceNote : string.Empty), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, equipmentId, status });
        }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "The machine status could not be updated. " + exception.Message); }
    }

    [NonAction]
    public async Task<IActionResult> GetNotifications([FromQuery] int staffUserId, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            if (await ReadProductionStaffAsync(connection, null, staffUserId, cancellationToken) == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required.");
            var branchId = await ReadBranchIdAsync(connection, null, staffUserId, cancellationToken);
            const string sql = @"SELECT n.NotificationId,COALESCE(NULLIF(n.TicketNumber,N''),n.ReferenceCode) AS TicketNumber,
COALESCE(NULLIF(n.ClientName,N''),LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName)))) AS ClientName,
n.RecipientEmail,n.Subject,n.Message,n.DeliveryStatus,n.SentBy,n.SentAt
FROM dbo.CustomerNotifications AS n LEFT JOIN dbo.Clients AS c ON c.ClientId=n.ClientId
WHERE n.Channel=N'Email' AND EXISTS (SELECT 1 FROM dbo.PrintOrders AS o WHERE o.BranchId=@BranchId AND o.TicketNumber=COALESCE(NULLIF(n.TicketNumber,N''),n.ReferenceCode))
AND (@Like=N'' OR COALESCE(NULLIF(n.TicketNumber,N''),n.ReferenceCode) LIKE @Like OR ISNULL(n.ClientName,N'') LIKE @Like OR ISNULL(n.RecipientEmail,N'') LIKE @Like OR ISNULL(n.Subject,N'') LIKE @Like OR ISNULL(n.Message,N'') LIKE @Like)
ORDER BY n.SentAt DESC,n.NotificationId DESC;";
            var items = new List<ProductionNotificationDto>();
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
            command.Parameters.Add("@Like", SqlDbType.NVarChar, 302).Value = string.IsNullOrWhiteSpace(search) ? string.Empty : "%" + search.Trim() + "%";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                items.Add(new ProductionNotificationDto { NotificationId = IntValue(reader, 0), TicketNumber = Text(reader, 1), ClientName = Text(reader, 2), RecipientEmail = Text(reader, 3), Subject = Text(reader, 4), Message = Text(reader, 5), DeliveryStatus = Text(reader, 6), SentBy = Text(reader, 7), SentAt = NullableDate(reader, 8) });
            return Ok(items);
        }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "Customer notifications could not be loaded. " + exception.Message); }
    }

    [NonAction]
    public async Task<IActionResult> UpdateTicket(int ticketId, [FromBody] UpdateProductionTicketRequest request, CancellationToken cancellationToken)
    {
        var status = NormalizeProductionStatus(request.ProductionStatus);
        if (ticketId <= 0 || !new[] { "Queued", "Printing", "Flagged - File Issue", "Ready for Pickup", "Completed" }.Contains(status, StringComparer.OrdinalIgnoreCase))
            return ApiError(StatusCodes.Status400BadRequest, "Choose a supported production status.");
        if (status == "Flagged - File Issue" && string.IsNullOrWhiteSpace(request.ProductionNotes)) return ApiError(StatusCodes.Status400BadRequest, "Enter the artwork issue reason before placing this ticket on hold.");
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var actor = await ReadProductionStaffAsync(connection, transaction, request.StaffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required to update production tickets.");
            var branchId = await ReadBranchIdAsync(connection, transaction, request.StaffUserId, cancellationToken);
            const string ticketSql = @"SELECT o.BranchId,o.MaterialId,o.Quantity,o.WidthInches,o.HeightInches,o.ProductionStatus,o.TicketNumber,m.UnitOfMeasure
FROM dbo.PrintOrders AS o WITH (UPDLOCK,HOLDLOCK) INNER JOIN dbo.Materials AS m ON m.MaterialId=o.MaterialId AND m.BranchId=o.BranchId
WHERE o.PrintOrderId=@TicketId AND o.BranchId=@BranchId AND ISNULL(o.IsArchived,0)=0;";
            int materialId, quantity; decimal width, height; string ticketNumber, unit, currentStatus;
            await using (var command = new SqlCommand(ticketSql, connection, transaction))
            {
                command.Parameters.Add("@TicketId", SqlDbType.Int).Value = ticketId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return ApiError(StatusCodes.Status404NotFound, "The ticket or its branch material is no longer available.");
                materialId = IntValue(reader, 1); quantity = IntValue(reader, 2); width = DecimalValue(reader, 3); height = DecimalValue(reader, 4);
                currentStatus = NormalizeProductionStatus(Text(reader, 5)); ticketNumber = Text(reader, 6); unit = Text(reader, 7);
            }
            if (!IsValidProductionTransition(currentStatus, status)) return ApiError(StatusCodes.Status409Conflict, "The requested production status transition is not allowed. Move tickets through the available production stages in order.");
            var machine = string.IsNullOrWhiteSpace(request.EquipmentName) || string.Equals(request.EquipmentName.Trim(), "Unassigned", StringComparison.OrdinalIgnoreCase) ? null : request.EquipmentName.Trim();
            if ((status == "Printing" || status == "Ready for Pickup" || status == "Completed") && machine == null) return ApiError(StatusCodes.Status400BadRequest, "Select an operational machine before printing or completing production.");
            if (machine != null)
            {
                await using var command = new SqlCommand("SELECT COUNT(1) FROM dbo.Equipment WITH (UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND MachineName=@Machine AND Status=N'Operational';", connection, transaction);
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                command.Parameters.Add("@Machine", SqlDbType.NVarChar, 100).Value = machine;
                if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) != 1) return ApiError(StatusCodes.Status400BadRequest, "Only an operational machine assigned to this branch can be selected.");
            }
            if (status == "Printing" || status == "Ready for Pickup" || status == "Completed")
            {
                var usage = MaterialStockLedger.CalculateUsage(unit, width, height, quantity);
                if (usage <= 0m) return ApiError(StatusCodes.Status400BadRequest, "The ticket has no valid production material requirement.");
                await MaterialStockLedger.ConsumeForOrderAsync(connection, transaction, ticketId, branchId, materialId, usage, ticketNumber, actor.Username, cancellationToken);
            }
            const string updateSql = @"UPDATE dbo.PrintOrders SET EquipmentName=@Machine,AssignedEquipment=@Machine,ArtworkFilePath=@Artwork,ProductionNotes=@Notes,
HoldReason=CASE WHEN @Status=N'Flagged - File Issue' THEN LEFT(@Notes,250) ELSE NULL END,
AssignedStaffId=COALESCE((SELECT u.UserId FROM dbo.Users AS u INNER JOIN dbo.StaffUsers AS s ON s.Username=u.Username WHERE s.StaffUserId=@StaffUserId),AssignedStaffId),
ProductionStaffUserId=@StaffUserId,ProductionStartedAt=CASE WHEN @Status=N'Printing' THEN ISNULL(ProductionStartedAt,SYSUTCDATETIME()) ELSE ProductionStartedAt END,
ProductionCompletedAt=CASE WHEN @Status IN (N'Ready for Pickup',N'Completed') THEN ISNULL(ProductionCompletedAt,SYSUTCDATETIME()) ELSE NULL END,
ReworkCount=ReworkCount+CASE WHEN ProductionStatus=N'Printing' AND @Status=N'Queued' THEN 1 ELSE 0 END,
ProductionStatus=@Status,Status=@Status,UpdatedAt=GETDATE() WHERE PrintOrderId=@TicketId AND BranchId=@BranchId AND ISNULL(IsArchived,0)=0;";
            await using (var command = new SqlCommand(updateSql, connection, transaction))
            {
                command.Parameters.Add("@Machine", SqlDbType.NVarChar, 100).Value = (object?)machine ?? DBNull.Value;
                command.Parameters.Add("@Artwork", SqlDbType.NVarChar, 1000).Value = (request.ArtworkFilePath ?? string.Empty).Trim();
                command.Parameters.Add("@Notes", SqlDbType.NVarChar, 1000).Value = (request.ProductionNotes ?? string.Empty).Trim();
                command.Parameters.Add("@Status", SqlDbType.NVarChar, 40).Value = status;
                command.Parameters.Add("@StaffUserId", SqlDbType.Int).Value = actor.StaffUserId;
                command.Parameters.Add("@TicketId", SqlDbType.Int).Value = ticketId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return ApiError(StatusCodes.Status404NotFound, "The ticket is no longer available.");
            }
            await InsertAuditAsync(connection, transaction, actor, "Production ticket updated", "Ticket=" + ticketNumber + "; Status=" + status + "; Equipment=" + (machine ?? "Unassigned"), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, printOrderId = ticketId, productionStatus = status });
        }
        catch (InvalidOperationException exception) { return ApiError(StatusCodes.Status409Conflict, "The production ticket could not be saved because material stock is unavailable. " + exception.Message); }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "The production ticket could not be saved. " + exception.Message); }
    }

    [NonAction]
    public async Task<IActionResult> SendNotification([FromBody] SendProductionNotificationRequest request, CancellationToken cancellationToken)
    {
        if (request.PrintOrderId <= 0 || string.IsNullOrWhiteSpace(request.RecipientEmail) || string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Message))
            return ApiError(StatusCodes.Status400BadRequest, "Select a ticket and provide a recipient, subject, and message.");
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await ReadProductionStaffAsync(connection, null, request.StaffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Production staff account is required to send customer notifications.");
            var branchId = await ReadBranchIdAsync(connection, null, request.StaffUserId, cancellationToken);
            int clientId; string ticketNumber, clientName;
            const string orderSql = @"SELECT o.ClientId,o.TicketNumber,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName)))
FROM dbo.PrintOrders AS o INNER JOIN dbo.Clients AS c ON c.ClientId=o.ClientId
WHERE o.PrintOrderId=@Id AND o.BranchId=@BranchId AND ISNULL(o.IsArchived,0)=0;";
            await using (var command = new SqlCommand(orderSql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = request.PrintOrderId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return ApiError(StatusCodes.Status404NotFound, "The selected production ticket is no longer available.");
                clientId = IntValue(reader, 0); ticketNumber = Text(reader, 1); clientName = Text(reader, 2);
            }
            var delivered = await TrySendEmailAsync(request.RecipientEmail.Trim(), request.Subject.Trim(), request.Message.Trim(), cancellationToken);
            var deliveryStatus = delivered ? "Sent" : "Logged (Offline/Demo)";
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (request.RecordInLog)
            {
                const string insertSql = @"INSERT dbo.CustomerNotifications(ClientId,ReferenceCode,TicketNumber,ClientName,Channel,RecipientEmail,Subject,Message,DeliveryStatus,SentBy,SentAt)
VALUES(@ClientId,@Ticket,@Ticket,@ClientName,N'Email',@Email,@Subject,@Message,@DeliveryStatus,@SentBy,SYSUTCDATETIME());";
                await using var command = new SqlCommand(insertSql, connection, transaction);
                command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
                command.Parameters.Add("@Ticket", SqlDbType.NVarChar, 50).Value = ticketNumber;
                command.Parameters.Add("@ClientName", SqlDbType.NVarChar, 200).Value = clientName;
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = request.RecipientEmail.Trim();
                command.Parameters.Add("@Subject", SqlDbType.NVarChar, 150).Value = request.Subject.Trim();
                command.Parameters.Add("@Message", SqlDbType.NVarChar, -1).Value = request.Message.Trim();
                command.Parameters.Add("@DeliveryStatus", SqlDbType.NVarChar, 30).Value = deliveryStatus;
                command.Parameters.Add("@SentBy", SqlDbType.NVarChar, 80).Value = actor.Username;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await InsertAuditAsync(connection, transaction, actor, "Customer Email", "Ticket=" + ticketNumber + "; recipient=" + request.RecipientEmail.Trim() + "; delivery=" + deliveryStatus + "; customer log=" + (request.RecordInLog ? "recorded" : "not requested"), cancellationToken, "Customer Notifications");
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { delivered, deliveryStatus, message = delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo)." });
        }
        catch (Exception exception) { return ApiError(StatusCodes.Status500InternalServerError, "The customer email could not be processed. " + exception.Message); }
    }

    private async Task<SqlConnection> OpenTenantConnectionAsync(CancellationToken cancellationToken)
    {
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var header = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(header) && (!int.TryParse(header, NumberStyles.None, CultureInfo.InvariantCulture, out companyId) || companyId <= 0)) throw new InvalidOperationException("X-Company-Id must contain a positive company ID.");
        var connection = new SqlConnection(DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId));
        try { await connection.OpenAsync(cancellationToken); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    private static async Task<StaffActor?> ReadProductionStaffAsync(SqlConnection connection, SqlTransaction? transaction, int staffUserId, CancellationToken cancellationToken)
    {
        if (staffUserId <= 0) return null;
        const string sql = @"SELECT s.StaffUserId,s.Username,s.RoleName
FROM dbo.StaffUsers s INNER JOIN dbo.Users u ON u.Username=s.Username
INNER JOIN dbo.Branches b ON b.BranchId=u.BranchId
WHERE s.StaffUserId=@Id AND s.IsActive=1 AND u.IsActive=1 AND b.Status=N'Active'
AND s.RoleName=N'Production' AND u.Role=N'Production'
AND EXISTS(SELECT 1 FROM dbo.Subscriptions sub WHERE sub.BranchId=u.BranchId AND sub.BillingStatus=N'Active' AND sub.RenewalDate>=CONVERT(date,GETDATE()));";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = staffUserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var role = Text(reader, 2);
        return string.Equals(role, "Production", StringComparison.OrdinalIgnoreCase) ? new StaffActor(reader.GetInt32(0), Text(reader, 1)) : null;
    }

    private static async Task<int> ReadBranchIdAsync(SqlConnection connection, SqlTransaction? transaction, int staffUserId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT u.BranchId FROM dbo.Users AS u INNER JOIN dbo.StaffUsers AS s ON s.Username=u.Username INNER JOIN dbo.Branches b ON b.BranchId=u.BranchId WHERE s.StaffUserId=@Id AND s.IsActive=1 AND u.IsActive=1 AND b.Status=N'Active' AND s.RoleName=N'Production' AND u.Role=N'Production' AND EXISTS(SELECT 1 FROM dbo.Subscriptions sub WHERE sub.BranchId=u.BranchId AND sub.BillingStatus=N'Active' AND sub.RenewalDate>=CONVERT(date,GETDATE()));";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = staffUserId;
        var value = await command.ExecuteScalarAsync(cancellationToken);
        if (value == null || value == DBNull.Value) throw new InvalidOperationException("The active Production account has no subscribed branch assignment.");
        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private static async Task<List<ProductionTicketDto>> ReadTicketsAsync(SqlConnection connection, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT o.PrintOrderId,o.TicketNumber,o.ClientId,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
c.EmailAddress,o.ProductCategory,o.Specifications,o.WidthInches,o.HeightInches,o.Quantity,o.ArtworkNotes,o.ArtworkFilePath,o.HoldReason,
COALESCE(NULLIF(LTRIM(RTRIM(o.AssignedEquipment)),N''),o.EquipmentName) AS EquipmentName,o.ProductionStatus,o.ProductionNotes,o.DueDate
FROM dbo.PrintOrders AS o INNER JOIN dbo.Clients AS c ON c.ClientId=o.ClientId
WHERE o.BranchId=@BranchId AND o.ProductionStatus IN (N'Queued',N'Printing',N'Flagged - File Issue',N'Ready for Pickup') AND ISNULL(o.Status,N'')<>N'Completed' AND ISNULL(o.IsArchived,0)=0
ORDER BY CASE WHEN o.ProductionStatus=N'Flagged - File Issue' THEN 0 WHEN o.DueDate<CONVERT(date,SYSUTCDATETIME()) THEN 1 ELSE 2 END,o.DueDate,o.CreatedAt;";
        var tickets = new List<ProductionTicketDto>();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            tickets.Add(new ProductionTicketDto { PrintOrderId = IntValue(reader, 0), TicketNumber = Text(reader, 1), ClientId = IntValue(reader, 2), ClientName = Text(reader, 3), ClientEmail = Text(reader, 4), ProductCategory = Text(reader, 5), Specifications = Text(reader, 6), WidthInches = DecimalValue(reader, 7), HeightInches = DecimalValue(reader, 8), Quantity = IntValue(reader, 9), ArtworkNotes = Text(reader, 10), ArtworkFilePath = Text(reader, 11), HoldReason = Text(reader, 12), EquipmentName = Text(reader, 13), ProductionStatus = Text(reader, 14), ProductionNotes = Text(reader, 15), DueDate = NullableDate(reader, 16) });
        return tickets;
    }

    private static async Task<List<ProductionEquipmentDto>> ReadEquipmentAsync(SqlConnection connection, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT e.EquipmentId,e.MachineName,e.MachineType,e.Status,e.DowntimeReason,COUNT(o.PrintOrderId) AS ActiveJobs,
 (SELECT COUNT(1) FROM dbo.PrintOrders AS done WHERE done.BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(done.AssignedEquipment,N''),done.EquipmentName)))=LTRIM(RTRIM(e.MachineName)) AND done.ProductionCompletedAt>=CONVERT(date,GETDATE()) AND done.ProductionCompletedAt<DATEADD(day,1,CONVERT(date,GETDATE())) AND ISNULL(done.IsArchived,0)=0) AS CompletedToday,
 (SELECT COUNT(1) FROM dbo.PrintOrders AS done WHERE done.BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(done.AssignedEquipment,N''),done.EquipmentName)))=LTRIM(RTRIM(e.MachineName)) AND done.ProductionCompletedAt>=DATEADD(week,DATEDIFF(week,0,GETDATE()),0) AND done.ProductionCompletedAt<DATEADD(day,1,CONVERT(date,GETDATE())) AND ISNULL(done.IsArchived,0)=0) AS CompletedThisWeek,
 COALESCE(STUFF((SELECT DISTINCT N', '+m.MaterialName FROM dbo.PrintOrders AS used INNER JOIN dbo.Materials AS m ON m.MaterialId=used.MaterialId WHERE used.BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(used.AssignedEquipment,N''),used.EquipmentName)))=LTRIM(RTRIM(e.MachineName)) AND used.ProductionCompletedAt IS NOT NULL AND ISNULL(used.IsArchived,0)=0 FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'') AS RecordedMaterials,
 CAST(CASE WHEN e.BranchId=@BranchId THEN 1 ELSE 0 END AS bit) AS CanUpdateStatus
FROM dbo.Equipment AS e LEFT JOIN dbo.PrintOrders AS o ON LTRIM(RTRIM(COALESCE(NULLIF(o.AssignedEquipment,N''),o.EquipmentName)))=LTRIM(RTRIM(e.MachineName)) AND o.Status IN (N'Queued',N'Printing') AND ISNULL(o.IsArchived,0)=0 AND o.BranchId=@BranchId
WHERE e.BranchId=@BranchId OR e.BranchId IS NULL GROUP BY e.EquipmentId,e.BranchId,e.MachineName,e.MachineType,e.Status,e.DowntimeReason ORDER BY e.EquipmentId;";
        var equipment = new List<ProductionEquipmentDto>();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) equipment.Add(new ProductionEquipmentDto { EquipmentId = IntValue(reader, 0), MachineName = Text(reader, 1), MachineType = Text(reader, 2), Status = Text(reader, 3), DowntimeReason = Text(reader, 4), ActiveJobs = IntValue(reader, 5), CompletedToday = IntValue(reader, 6), CompletedThisWeek = IntValue(reader, 7), RecordedMaterials = Text(reader, 8), CanUpdateStatus = !reader.IsDBNull(9) && reader.GetBoolean(9) });
        return equipment;
    }

    private async Task<bool> TrySendEmailAsync(string recipientEmail, string subject, string message, CancellationToken cancellationToken)
    {
        var smtpUser = configuration["SmtpUser"]; var smtpPassword = configuration["SmtpPass"];
        if (string.IsNullOrWhiteSpace(smtpUser) || string.IsNullOrWhiteSpace(smtpPassword)) return false;
        var host = configuration["SmtpHost"];
        if (string.IsNullOrWhiteSpace(host)) host = "smtp.gmail.com";
        if (!int.TryParse(configuration["SmtpPort"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)) port = 587;
        if (port < 1 || port > 65535) throw new InvalidOperationException("SmtpPort must be a valid TCP port number.");
        try
        {
            using var mail = new MailMessage(new MailAddress(smtpUser.Trim()), new MailAddress(recipientEmail)) { Subject = subject, Body = message, IsBodyHtml = false };
            using var client = new SmtpClient(host, port) { EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network, UseDefaultCredentials = false, Credentials = new NetworkCredential(smtpUser, smtpPassword) };
            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(mail, cancellationToken);
            return true;
        }
        catch (SmtpException) { return false; }
    }

    private static async Task InsertAuditAsync(SqlConnection connection, SqlTransaction transaction, StaffActor actor, string action, string details, CancellationToken cancellationToken, string module = "Production")
    {
        await AuditLogger.LogAsync(connection, transaction, null, null, "Production", actor.Username, module, action, details, cancellationToken);
    }

    private static IActionResult ApiError(int statusCode, string message) => new ObjectResult(new { error = message }) { StatusCode = statusCode };
    private static string NormalizeProductionStatus(string? value) => string.Equals(value, "On Hold", StringComparison.OrdinalIgnoreCase) ? "Flagged - File Issue" : value?.Trim() ?? string.Empty;
    private static bool IsValidProductionTransition(string currentStatus, string nextStatus)
    {
        if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase)) return true;
        return currentStatus switch
        {
            "Queued" => nextStatus is "Printing" or "Flagged - File Issue",
            "Printing" => nextStatus is "Queued" or "Flagged - File Issue" or "Ready for Pickup",
            "Flagged - File Issue" => nextStatus == "Queued",
            "Ready for Pickup" => nextStatus == "Completed",
            _ => false
        };
    }
    private static string Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;
    private static int IntValue(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    private static decimal DecimalValue(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? 0m : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    private static DateTime? NullableDate(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);

    private sealed record StaffActor(int StaffUserId, string Username);
    public sealed class ProductionDashboardResponse { public List<ProductionTicketDto> Tickets { get; set; } = new(); public List<ProductionEquipmentDto> Equipment { get; set; } = new(); }
    public sealed class ProductionTicketDto
    {
        public int PrintOrderId { get; set; } public int ClientId { get; set; } public string TicketNumber { get; set; } = string.Empty; public string ClientName { get; set; } = string.Empty; public string ClientEmail { get; set; } = string.Empty;
        public string ProductCategory { get; set; } = string.Empty; public string Specifications { get; set; } = string.Empty; public decimal WidthInches { get; set; } public decimal HeightInches { get; set; } public int Quantity { get; set; }
        public string ArtworkNotes { get; set; } = string.Empty; public string ArtworkFilePath { get; set; } = string.Empty; public string HoldReason { get; set; } = string.Empty; public string EquipmentName { get; set; } = string.Empty; public string ProductionStatus { get; set; } = string.Empty; public string ProductionNotes { get; set; } = string.Empty; public DateTime? DueDate { get; set; }
    }
    public sealed class ProductionEquipmentDto { public int EquipmentId { get; set; } public string MachineName { get; set; } = string.Empty; public string MachineType { get; set; } = string.Empty; public string Status { get; set; } = string.Empty; public string DowntimeReason { get; set; } = string.Empty; public int ActiveJobs { get; set; } public int CompletedToday { get; set; } public int CompletedThisWeek { get; set; } public string RecordedMaterials { get; set; } = string.Empty; public bool CanUpdateStatus { get; set; } }
    public sealed class UpdateProductionEquipmentRequest { public int StaffUserId { get; set; } public string Status { get; set; } = string.Empty; public string DowntimeReason { get; set; } = string.Empty; }
    public sealed class ProductionNotificationDto { public int NotificationId { get; set; } public string TicketNumber { get; set; } = string.Empty; public string ClientName { get; set; } = string.Empty; public string RecipientEmail { get; set; } = string.Empty; public string Subject { get; set; } = string.Empty; public string Message { get; set; } = string.Empty; public string DeliveryStatus { get; set; } = string.Empty; public string SentBy { get; set; } = string.Empty; public DateTime? SentAt { get; set; } }
    public sealed class UpdateProductionTicketRequest { public int StaffUserId { get; set; } public string EquipmentName { get; set; } = string.Empty; public string ProductionStatus { get; set; } = string.Empty; public string ArtworkFilePath { get; set; } = string.Empty; public string ProductionNotes { get; set; } = string.Empty; }
    public sealed class SendProductionNotificationRequest { public int StaffUserId { get; set; } public int PrintOrderId { get; set; } public string RecipientEmail { get; set; } = string.Empty; public string Subject { get; set; } = string.Empty; public string Message { get; set; } = string.Empty; public bool RecordInLog { get; set; } = true; }
}