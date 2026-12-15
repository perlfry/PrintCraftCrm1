using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.FrontDesk;

[ApiController]
[Route("api/frontdesk/print-orders")]
public sealed class PrintOrdersController : ControllerBase
{
    private readonly IConfiguration configuration;
    private readonly string masterConnectionString;

    public PrintOrdersController(IConfiguration configuration)
    {
        this.configuration = configuration;
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalog(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status401Unauthorized, "A signed-in Front Desk account assigned to an active branch is required.");
            var clients = new List<ClientOption>();
            await using (var command = new SqlCommand("SELECT c.ClientId,c.FirstName,c.MiddleName,c.LastName,c.CompanyName,c.EmailAddress,c.IsActive,LTRIM(RTRIM(CONCAT(c.FirstName,' ',NULLIF(c.MiddleName,''),' ',c.LastName))) AS DisplayName FROM dbo.Clients AS c WHERE c.IsActive=1 ORDER BY DisplayName;", connection))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                    clients.Add(new ClientOption { ClientId = reader.GetInt32(0), FirstName = StringValue(reader, 1), MiddleName = StringValue(reader, 2), LastName = StringValue(reader, 3), CompanyName = StringValue(reader, 4), EmailAddress = StringValue(reader, 5), IsActive = reader.GetBoolean(6), DisplayName = StringValue(reader, 7) });
            }

            var materials = new List<MaterialOption>();
            await using (var command = new SqlCommand("SELECT MaterialId,MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel FROM dbo.Materials WHERE IsActive=1 AND BranchId=@BranchId ORDER BY MaterialName;", connection))
            {
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                    materials.Add(new MaterialOption { MaterialId = reader.GetInt32(0), MaterialCode = StringValue(reader, 1), MaterialName = StringValue(reader, 2), Category = StringValue(reader, 3), UnitOfMeasure = StringValue(reader, 4), UnitCost = DecimalValue(reader, 5), QuantityOnHand = DecimalValue(reader, 6), ReorderLevel = DecimalValue(reader, 7) });
            }

            var services = new List<ServiceOption>();
            var categories = new List<string>();
            await using (var command = new SqlCommand("SELECT ServiceId,ServiceName,Category,UnitType,BasePrice AS SellingPrice,MaterialCost FROM dbo.ServiceCatalog WHERE IsActive=1 ORDER BY Category,ServiceName;", connection))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    var category = StringValue(reader, 2);
                    services.Add(new ServiceOption { ServiceId = reader.GetInt32(0), ServiceName = StringValue(reader, 1), Category = category, UnitOfMeasure = StringValue(reader, 3), SellingPrice = DecimalValue(reader, 4), MaterialCost = DecimalValue(reader, 5) });
                    if (!string.IsNullOrWhiteSpace(category) && !categories.Contains(category, StringComparer.OrdinalIgnoreCase)) categories.Add(category);
                }
            }

            return Ok(new { clients, materials, services, categories });
        }
        catch (Exception exception)
        {
            return ApiError(StatusCodes.Status500InternalServerError, "The print-order catalog could not be loaded. " + exception.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders([FromQuery] string? search, [FromQuery] string? statusFilter, [FromQuery] string? serviceFilter, [FromQuery] int dueFilter = 0, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status401Unauthorized, "A signed-in Front Desk account assigned to an active branch is required.");
            var allOrders = await ReadOrdersAsync(connection, actor.BranchId, cancellationToken);
            var queue = BuildQueue(allOrders, search ?? string.Empty, statusFilter ?? "All orders", serviceFilter ?? string.Empty, dueFilter);
            return Ok(queue);
        }
        catch (Exception exception)
        {
            return ApiError(StatusCodes.Status500InternalServerError, "Print orders could not be loaded. " + exception.Message);
        }
    }

    [HttpGet("price-preview")]
    public async Task<IActionResult> GetPricePreview([FromQuery] int materialId, [FromQuery] int serviceId, [FromQuery] decimal width, [FromQuery] decimal height, [FromQuery] int quantity, [FromQuery] decimal discount, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status401Unauthorized, "A signed-in Front Desk account assigned to an active branch is required.");
            var material = materialId > 0 ? await ReadMaterialAsync(connection, null, materialId, actor.BranchId, cancellationToken) : null;
            var service = serviceId > 0 ? await ReadServiceAsync(connection, serviceId, cancellationToken) : null;
            if (materialId > 0 && material == null) return ApiError(StatusCodes.Status404NotFound, "The selected material is no longer available.");
            if (serviceId > 0 && service == null) return ApiError(StatusCodes.Status404NotFound, "The selected service is no longer available.");
            if (material != null && service != null && !IsMaterialCompatible(service, material)) return ApiError(StatusCodes.Status400BadRequest, "The selected material is not compatible with this service.");
            var amounts = CalculateAmounts(material, service, width, height, Math.Max(1, quantity), Math.Max(0m, discount));
            var availability = GetAvailability(material);
            return Ok(new PricePreview { Subtotal = amounts.Subtotal, Total = amounts.Total, AvailabilityText = availability.Text, AvailabilityForeColor = availability.ForeColor, AvailabilityBackColor = availability.BackColor, OutOfStock = availability.OutOfStock });
        }
        catch (Exception exception)
        {
            return ApiError(StatusCodes.Status500InternalServerError, "The order estimate could not be calculated. " + exception.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] SavePrintOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await SaveOrderAsync(request, null, cancellationToken);
        return result.Result;
    }

    [HttpPut("{orderId:int}")]
    public async Task<IActionResult> UpdateOrder(int orderId, [FromBody] SavePrintOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await SaveOrderAsync(request, orderId, cancellationToken);
        return result.Result;
    }

    [HttpPut("{orderId:int}/archive")]
    public async Task<IActionResult> SetArchived(int orderId, [FromBody] ArchivePrintOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var actor = await ReadActiveFrontDeskStaffAsync(connection, transaction, request.StaffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Front Desk staff account is required to archive or restore print orders.");

            var order = await ReadOrderByIdAsync(connection, transaction, orderId, actor.BranchId, cancellationToken);
            if (order == null) return ApiError(StatusCodes.Status404NotFound, "The print order no longer exists.");
            var status = request.Archived ? "Archived|" + RemoveArchivePrefix(order.Status) : RemoveArchivePrefix(order.Status);
            await using (var command = new SqlCommand("UPDATE dbo.PrintOrders SET Status=@Status WHERE PrintOrderId=@PrintOrderId AND BranchId=@BranchId;", connection, transaction))
            {
                command.Parameters.Add("@Status", SqlDbType.NVarChar, 40).Value = status;
                command.Parameters.Add("@PrintOrderId", SqlDbType.Int).Value = orderId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return ApiError(StatusCodes.Status404NotFound, "The print order no longer exists.");
            }
            await InsertAuditAsync(connection, transaction, actor, request.Archived ? "Print order archived" : "Print order restored", "PrintOrderId=" + orderId.ToString(CultureInfo.InvariantCulture), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, archived = request.Archived });
        }
        catch (Exception exception)
        {
            return ApiError(StatusCodes.Status500InternalServerError, "The print order could not be archived or restored. " + exception.Message);
        }
    }

    [HttpPost("{orderId:int}/release")]
    public async Task<IActionResult> ReleaseOrder(int orderId, [FromBody] ReleaseOrderRequest request, CancellationToken cancellationToken)
    {
        if (orderId <= 0) return ApiError(StatusCodes.Status400BadRequest, "Choose a valid print order to release.");
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var actor = await ReadActiveFrontDeskStaffAsync(connection, transaction, request.StaffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Front Desk staff account is required to release print orders.");

            string status;
            string productionStatus;
            await using (var command = new SqlCommand("SELECT Status,ProductionStatus FROM dbo.PrintOrders WITH (UPDLOCK,HOLDLOCK) WHERE PrintOrderId=@PrintOrderId AND BranchId=@BranchId AND ISNULL(IsArchived,0)=0;", connection, transaction))
            {
                command.Parameters.Add("@PrintOrderId", SqlDbType.Int).Value = orderId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return ApiError(StatusCodes.Status404NotFound, "The print order is not available in this branch.");
                status = StringValue(reader, 0);
                productionStatus = StringValue(reader, 1);
            }
            if (IsArchived(status) || (!IsReady(productionStatus) && !string.Equals(productionStatus, "Completed", StringComparison.OrdinalIgnoreCase)))
                return ApiError(StatusCodes.Status409Conflict, "Production must mark this order Ready for Pickup or Completed before it can be released.");
            if (await ExistsAsync(connection, transaction, "SELECT COUNT(1) FROM dbo.AuditLogs WITH (UPDLOCK,HOLDLOCK) WHERE Module=N'Print Orders' AND Action=N'Print order released' AND Details LIKE N'PrintOrderId='+CONVERT(NVARCHAR(20),@Id)+N';%'", orderId, cancellationToken))
                return ApiError(StatusCodes.Status409Conflict, "This print order has already been released.");
            var paidInvoiceCount = await ScalarCountAsync(connection, transaction, "SELECT COUNT(1) FROM dbo.PaymentTransactions WITH (UPDLOCK,HOLDLOCK) WHERE PrintOrderId=@Id AND ISNULL(IsArchived,0)=0 AND InvoiceStatus=N'Paid' AND BalanceRemaining<=0 AND AmountPaid>=NetTotal;", orderId, cancellationToken);
            if (paidInvoiceCount == 0) return ApiError(StatusCodes.Status409Conflict, "Record full payment on the active invoice before releasing this order.");

            await using (var command = new SqlCommand("UPDATE dbo.PrintOrders SET Status=N'Completed',UpdatedAt=SYSUTCDATETIME() WHERE PrintOrderId=@PrintOrderId AND BranchId=@BranchId AND ISNULL(IsArchived,0)=0;", connection, transaction))
            {
                command.Parameters.Add("@PrintOrderId", SqlDbType.Int).Value = orderId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return ApiError(StatusCodes.Status404NotFound, "The print order is no longer available.");
            }
            var details = "PrintOrderId=" + orderId.ToString(CultureInfo.InvariantCulture) + "; Status=Completed; PreviousStatus=" + status;
            await InsertAuditAsync(connection, transaction, actor, "Print order updated", "PrintOrderId=" + orderId.ToString(CultureInfo.InvariantCulture) + "; Status=Completed", cancellationToken);
            await InsertAuditAsync(connection, transaction, actor, "Print order released", details, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, printOrderId = orderId, status = "Completed", released = true });
        }
        catch (Exception exception)
        {
            return ApiError(StatusCodes.Status500InternalServerError, "The print order could not be released. " + exception.Message);
        }
    }

    [HttpPost("{orderId:int}/pickup-notification")]
    public async Task<IActionResult> SendPickupNotification(int orderId, [FromBody] PickupNotificationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var actor = await ReadActiveFrontDeskStaffAsync(connection, null, request.StaffUserId, cancellationToken);
            if (actor == null) return ApiError(StatusCodes.Status403Forbidden, "An active Front Desk staff account is required to send pickup notifications.");

            var order = await ReadOrderByIdAsync(connection, null, orderId, actor.BranchId, cancellationToken);
            if (order == null || IsArchived(order.Status)) return ApiError(StatusCodes.Status404NotFound, "The selected print order is no longer available.");
            var email = await ReadClientEmailAsync(connection, order.ClientId, cancellationToken);
            if (string.IsNullOrWhiteSpace(email)) return ApiError(StatusCodes.Status400BadRequest, "The selected client has no email address. Add an email address before sending a pickup update.");

            const string subject = "Your PrintCraft order is ready for pickup";
            var message = "Your print order " + order.TicketNumber + " is ready for pickup. Please contact the front desk to arrange collection.";
            var delivered = await TrySendEmailAsync(email, subject, message, cancellationToken);
            var deliveryStatus = delivered ? "Sent" : "Logged (Offline/Demo)";
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await using (var command = new SqlCommand("INSERT dbo.CustomerNotifications (ClientId,ReferenceCode,TicketNumber,ClientName,Channel,RecipientEmail,Subject,Message,DeliveryStatus,SentBy,SentAt) SELECT o.ClientId,o.TicketNumber,o.TicketNumber,LTRIM(RTRIM(CONCAT(c.FirstName,' ',NULLIF(c.MiddleName,''),' ',c.LastName))),N'Email',@Email,@Subject,@Message,@DeliveryStatus,@SentBy,SYSUTCDATETIME() FROM dbo.PrintOrders AS o INNER JOIN dbo.Clients AS c ON c.ClientId=o.ClientId WHERE o.PrintOrderId=@PrintOrderId AND o.BranchId=@BranchId AND o.Status NOT LIKE N'Archived|%';", connection, transaction))
            {
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email.Trim();
                command.Parameters.Add("@Subject", SqlDbType.NVarChar, 150).Value = subject;
                command.Parameters.Add("@Message", SqlDbType.NVarChar, -1).Value = message;
                command.Parameters.Add("@DeliveryStatus", SqlDbType.NVarChar, 30).Value = deliveryStatus;
                command.Parameters.Add("@SentBy", SqlDbType.NVarChar, 80).Value = actor.Username;
                command.Parameters.Add("@PrintOrderId", SqlDbType.Int).Value = orderId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return ApiError(StatusCodes.Status404NotFound, "The selected print order is no longer available for notification.");
            }
            await InsertAuditAsync(connection, transaction, actor, "Customer Email", "Ticket=" + order.TicketNumber + "; recipient=" + email.Trim() + "; delivery=" + deliveryStatus, cancellationToken, "Customer Notifications");
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { delivered, deliveryStatus, message = delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo)." });
        }
        catch (Exception exception)
        {
            return ApiError(StatusCodes.Status500InternalServerError, "The pickup email could not be processed. " + exception.Message);
        }
    }

    private async Task<(IActionResult Result, int OrderId)> SaveOrderAsync(SavePrintOrderRequest request, int? orderId, CancellationToken cancellationToken)
    {
        try
        {
            var validation = ValidateRequest(request);
            if (validation != null) return (BadRequest(validation), 0);
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var actor = await ReadActiveFrontDeskStaffAsync(connection, transaction, request.StaffUserId, cancellationToken);
            if (actor == null) return (StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Error = "An active Front Desk staff account is required to create or update print orders.", Field = "StaffUserId" }), 0);

            var clientIsActive = await ExistsAsync(connection, transaction, "SELECT COUNT(1) FROM dbo.Clients WHERE ClientId=@Id AND IsActive=1", request.ClientId, cancellationToken);
            var material = await ReadMaterialAsync(connection, transaction, request.MaterialId, actor.BranchId, cancellationToken);
            var service = await ReadServiceAsync(connection, transaction, request.ServiceId, cancellationToken);
            if (!clientIsActive) return (BadRequest(new ApiErrorResponse { Error = "The selected client is no longer active.", Field = "ClientId" }), 0);
            if (material == null) return (BadRequest(new ApiErrorResponse { Error = "The selected material is no longer available.", Field = "MaterialId" }), 0);
            if (service == null) return (BadRequest(new ApiErrorResponse { Error = "The selected service is no longer available.", Field = "ServiceId" }), 0);
            if (!IsMaterialCompatible(service, material)) return (BadRequest(new ApiErrorResponse { Error = "Choose a material compatible with the selected service.", Field = "MaterialId" }), 0);
            if (!orderId.HasValue && material.QuantityOnHand <= 0m) return (BadRequest(new ApiErrorResponse { Error = "The selected material is out of stock. Choose another material before creating the order.", Field = "MaterialId" }), 0);
            if (IsDimensionBased(service))
            {
                if (request.Width <= 0m) return (BadRequest(new ApiErrorResponse { Error = "Enter a width greater than zero for this dimension-based service.", Field = "Width" }), 0);
                if (request.Height <= 0m) return (BadRequest(new ApiErrorResponse { Error = "Enter a height greater than zero for this dimension-based service.", Field = "Height" }), 0);
            }
            else
            {
                request.Width = 0m;
                request.Height = 0m;
            }

            var amounts = CalculateAmounts(material, service, request.Width, request.Height, request.Quantity, request.Discount);
            if (amounts.Total <= 0m) return (BadRequest(new ApiErrorResponse { Error = "The total amount must be greater than zero.", Field = "Discount" }), 0);
            if (await HasDuplicateOrderAsync(connection, transaction, request, service.Category, actor.BranchId, orderId, cancellationToken))
                return (Conflict(new ApiErrorResponse { Error = "An active print order with the same client and specifications already exists for today.", Duplicate = true }), 0);

            var branchId = actor.BranchId;

            var status = orderId.HasValue ? request.Status.Trim() : "Queued";
            if (orderId.HasValue)
            {
                var existing = await ReadOrderByIdAsync(connection, transaction, orderId.Value, actor.BranchId, cancellationToken);
                if (existing == null) return (NotFound(new ApiErrorResponse { Error = "The print order no longer exists." }), 0);
                var consumed = await ExistsAsync(connection, transaction, "SELECT COUNT(1) FROM dbo.MaterialOrderConsumptions WHERE PrintOrderId=@Id", orderId.Value, cancellationToken);
                if (consumed && (existing.MaterialId != request.MaterialId || existing.Quantity != request.Quantity || existing.WidthInches != request.Width || existing.HeightInches != request.Height))
                    return (Conflict(new ApiErrorResponse { Error = "Material, dimensions, and quantity cannot be changed after stock has been consumed for this order." }), 0);
                if (IsArchived(existing.Status)) status = "Archived|" + RemoveArchivePrefix(status);
                else if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) && !string.Equals(existing.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                    return (Conflict(new ApiErrorResponse { Error = "Use Release / picked up after production is complete and the invoice is fully paid." }), 0);
                await using var command = new SqlCommand("UPDATE dbo.PrintOrders SET ClientId=@ClientId,MaterialId=@MaterialId,ProductCategory=@Category,Specifications=@Specifications,WidthInches=@Width,HeightInches=@Height,Quantity=@Quantity,ArtworkNotes=@ArtworkNotes,Status=@Status,Subtotal=@Subtotal,DiscountAmount=@Discount,TotalAmount=@Total,DueDate=@DueDate WHERE PrintOrderId=@PrintOrderId AND BranchId=@BranchId;", connection, transaction);
                AddOrderParameters(command, request, service.Category, material.MaterialName, status, amounts);
                command.Parameters.Add("@PrintOrderId", SqlDbType.Int).Value = orderId.Value;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return (NotFound(new ApiErrorResponse { Error = "The print order no longer exists." }), 0);
                await InsertAuditAsync(connection, transaction, actor, "Print order updated", "PrintOrderId=" + orderId.Value.ToString(CultureInfo.InvariantCulture) + "; Status=" + status, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return (Ok(new { success = true, orderId = orderId.Value }), orderId.Value);
            }

            var ticketNumber = "PC-" + DateTime.Now.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
            var usage = MaterialStockLedger.CalculateUsage(material.UnitOfMeasure, request.Width, request.Height, request.Quantity);
            await MaterialStockLedger.EnsureAvailableAsync(connection, transaction, branchId, material.MaterialId, usage, cancellationToken);
            await using (var command = new SqlCommand("INSERT dbo.PrintOrders (TicketNumber,ClientId,MaterialId,ProductCategory,Specifications,WidthInches,HeightInches,Quantity,ArtworkNotes,Status,Subtotal,DiscountAmount,TotalAmount,PaymentStatus,DueDate,CreatedAt,CreatedByStaffUserId,BranchId,ProductionStatus) OUTPUT INSERTED.PrintOrderId VALUES (@TicketNumber,@ClientId,@MaterialId,@Category,@Specifications,@Width,@Height,@Quantity,@ArtworkNotes,@Status,@Subtotal,@Discount,@Total,N'Unpaid',@DueDate,SYSUTCDATETIME(),@CreatedByStaffUserId,@BranchId,N'Queued');", connection, transaction))
            {
                AddOrderParameters(command, request, service.Category, material.MaterialName, status, amounts);
                command.Parameters.Add("@TicketNumber", SqlDbType.NVarChar, 50).Value = ticketNumber;
                command.Parameters.Add("@CreatedByStaffUserId", SqlDbType.Int).Value = actor.StaffUserId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                var newId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
                await InsertAuditAsync(connection, transaction, actor, "Print order created", "Ticket=" + ticketNumber + "; ClientId=" + request.ClientId.ToString(CultureInfo.InvariantCulture) + "; BranchId=" + branchId.ToString(CultureInfo.InvariantCulture), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return (CreatedAtAction(nameof(GetOrders), new { }, new { success = true, orderId = newId, ticketNumber }), newId);
            }
        }
        catch (InvalidOperationException exception)
        {
            return (ApiError(StatusCodes.Status409Conflict, "The print order could not be saved because material stock is unavailable. " + exception.Message), 0);
        }
        catch (Exception exception)
        {
            return (ApiError(StatusCodes.Status500InternalServerError, orderId.HasValue ? "The print order could not be updated. " + exception.Message : "The print order could not be created. " + exception.Message), 0);
        }
    }

    private static async Task<List<PrintOrderDto>> ReadOrdersAsync(SqlConnection connection, int branchId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT o.PrintOrderId,o.TicketNumber,o.ClientId,o.BranchId,o.MaterialId,LTRIM(RTRIM(CONCAT(c.FirstName,' ',NULLIF(c.MiddleName,''),' ',c.LastName))) AS ClientName,c.EmailAddress AS ClientEmail,o.ProductCategory,m.MaterialName AS MaterialType,m.MaterialName,o.WidthInches,o.HeightInches,o.Quantity,o.ArtworkNotes,o.Status,o.Subtotal,o.DiscountAmount,o.TotalAmount,o.PaymentStatus,o.DueDate,o.CreatedAt,o.ProductionStatus,CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.AuditLogs a WHERE a.Module=N'Print Orders' AND a.Action=N'Print order released' AND a.Details LIKE N'PrintOrderId='+CONVERT(NVARCHAR(20),o.PrintOrderId)+N';%') THEN 1 ELSE 0 END AS BIT) AS IsReleased FROM dbo.PrintOrders AS o LEFT JOIN dbo.Clients AS c ON c.ClientId=o.ClientId LEFT JOIN dbo.Materials AS m ON m.MaterialId=o.MaterialId WHERE o.BranchId=@BranchId ORDER BY o.CreatedAt DESC;";
        var orders = new List<PrintOrderDto>();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) orders.Add(ReadOrder(reader));
        return orders;
    }

    private static PrintOrdersQueueResponse BuildQueue(List<PrintOrderDto> allOrders, string search, string statusFilter, string serviceFilter, int dueFilter)
    {
        var queued = 0;
        var printing = 0;
        var complete = 0;
        var ready = 0;
        var archived = 0;
        var dueToday = 0;
        foreach (var order in allOrders)
        {
            if (IsArchived(order.Status)) { archived++; continue; }
            var normalized = NormalizeStatus(order.Status);
            if (normalized == "Queued") queued++;
            else if (normalized == "Printing") printing++;
            else if (normalized == "Complete") complete++;
            if (IsReady(order.Status)) ready++;
            if (order.DueDate.HasValue && order.DueDate.Value.Date == DateTime.Today && !string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase)) dueToday++;
        }

        var filtered = allOrders.Where(order =>
        {
            var isArchived = IsArchived(order.Status);
            var normalized = NormalizeStatus(RemoveArchivePrefix(order.Status));
            if (statusFilter == "Archived" && !isArchived) return false;
            if (statusFilter != "Archived" && isArchived) return false;
            if (statusFilter == "Ready" && (!IsReady(order.Status) || isArchived)) return false;
            if (statusFilter != "All orders" && statusFilter != "Archived" && statusFilter != "Ready" && (isArchived || !string.Equals(normalized, statusFilter, StringComparison.OrdinalIgnoreCase))) return false;
            if (!string.IsNullOrWhiteSpace(serviceFilter) && !string.Equals(order.ProductCategory, serviceFilter, StringComparison.OrdinalIgnoreCase)) return false;
            if (!string.IsNullOrWhiteSpace(search) && !Contains(order.TicketNumber, search) && !Contains(order.ClientName, search) && !Contains(order.ProductCategory, search) && !Contains(order.Status, search)) return false;
            var dueDate = order.DueDate.HasValue ? order.DueDate.Value.Date : DateTime.MinValue;
            if (dueFilter == 1 && dueDate != DateTime.Today) return false;
            if (dueFilter == 2 && (dueDate == DateTime.MinValue || dueDate >= DateTime.Today)) return false;
            if (dueFilter == 3 && (dueDate < DateTime.Today || dueDate > DateTime.Today.AddDays(7))) return false;
            return true;
        }).ToList();

        return new PrintOrdersQueueResponse
        {
            Orders = filtered,
            Counts = new PrintOrdersCountResponse { AllCount = allOrders.Count - archived, QueuedCount = queued, PrintingCount = printing, CompleteCount = complete, ReadyCount = ready, ArchivedCount = archived, DueTodayCount = dueToday },
            ShowingText = "Showing " + filtered.Count.ToString("N0", CultureInfo.CurrentCulture) + " orders"
        };
    }

    private async Task<SqlConnection> OpenTenantConnectionAsync(CancellationToken cancellationToken)
    {
        var companyHeader = Request.Headers["X-Company-Id"].FirstOrDefault();
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        if (!string.IsNullOrWhiteSpace(companyHeader) && (!int.TryParse(companyHeader, NumberStyles.None, CultureInfo.InvariantCulture, out companyId) || companyId <= 0))
            throw new InvalidOperationException("The X-Company-Id header must contain a positive company ID.");
        var connectionString = DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId);
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task<MaterialOption?> ReadMaterialAsync(SqlConnection connection, SqlTransaction? transaction, int materialId, int branchId, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT MaterialId,MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel FROM dbo.Materials WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1;", connection, transaction);
        command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = materialId;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new MaterialOption { MaterialId = reader.GetInt32(0), MaterialCode = StringValue(reader, 1), MaterialName = StringValue(reader, 2), Category = StringValue(reader, 3), UnitOfMeasure = StringValue(reader, 4), UnitCost = DecimalValue(reader, 5), QuantityOnHand = DecimalValue(reader, 6), ReorderLevel = DecimalValue(reader, 7) };
    }

    private static async Task<ServiceOption?> ReadServiceAsync(SqlConnection connection, int serviceId, CancellationToken cancellationToken)
    {
        return await ReadServiceAsync(connection, null, serviceId, cancellationToken);
    }

    private static async Task<ServiceOption?> ReadServiceAsync(SqlConnection connection, SqlTransaction? transaction, int serviceId, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT ServiceId,ServiceName,Category,UnitType,BasePrice,MaterialCost FROM dbo.ServiceCatalog WHERE ServiceId=@ServiceId AND IsActive=1;", connection, transaction);
        command.Parameters.Add("@ServiceId", SqlDbType.Int).Value = serviceId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new ServiceOption { ServiceId = reader.GetInt32(0), ServiceName = StringValue(reader, 1), Category = StringValue(reader, 2), UnitOfMeasure = StringValue(reader, 3), SellingPrice = DecimalValue(reader, 4), MaterialCost = DecimalValue(reader, 5) };
    }

    private static async Task<bool> ExistsAsync(SqlConnection connection, SqlTransaction transaction, string sql, int id, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<int> ScalarCountAsync(SqlConnection connection, SqlTransaction transaction, string sql, int id, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<bool> HasDuplicateOrderAsync(SqlConnection connection, SqlTransaction transaction, SavePrintOrderRequest request, string category, int branchId, int? ignoreId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.PrintOrders WHERE BranchId=@BranchId AND ClientId=@ClientId AND MaterialId=@MaterialId AND ProductCategory=@Category AND WidthInches=@Width AND HeightInches=@Height AND Quantity=@Quantity AND CreatedAt>=@StartOfToday AND CreatedAt<@StartOfTomorrow AND Status NOT LIKE N'Archived|%' AND Status<>N'Completed' AND (@IgnoreId IS NULL OR PrintOrderId<>@IgnoreId);";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = request.ClientId;
        command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = request.MaterialId;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = category;
        command.Parameters.Add("@Width", SqlDbType.Decimal).Value = request.Width;
        command.Parameters.Add("@Height", SqlDbType.Decimal).Value = request.Height;
        command.Parameters.Add("@Quantity", SqlDbType.Int).Value = request.Quantity;
        command.Parameters.Add("@StartOfToday", SqlDbType.DateTime2).Value = DateTime.Today;
        command.Parameters.Add("@StartOfTomorrow", SqlDbType.DateTime2).Value = DateTime.Today.AddDays(1);
        command.Parameters.Add("@IgnoreId", SqlDbType.Int).Value = (object?)ignoreId ?? DBNull.Value;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<StaffActor?> ReadActiveFrontDeskStaffAsync(SqlConnection connection, SqlTransaction? transaction, int staffUserId, CancellationToken cancellationToken)
    {
        var actor = await FrontDeskBranchScope.FromStaffIdAsync(connection, transaction, staffUserId, cancellationToken);
        return actor == null ? null : new StaffActor(actor.StaffUserId, actor.Username, actor.BranchId);
    }

    private static async Task<PrintOrderDto?> ReadOrderByIdAsync(SqlConnection connection, SqlTransaction? transaction, int id, int branchId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT o.PrintOrderId,o.TicketNumber,o.ClientId,o.BranchId,o.MaterialId,LTRIM(RTRIM(CONCAT(c.FirstName,' ',NULLIF(c.MiddleName,''),' ',c.LastName))) AS ClientName,c.EmailAddress AS ClientEmail,o.ProductCategory,m.MaterialName AS MaterialType,m.MaterialName,o.WidthInches,o.HeightInches,o.Quantity,o.ArtworkNotes,o.Status,o.Subtotal,o.DiscountAmount,o.TotalAmount,o.PaymentStatus,o.DueDate,o.CreatedAt,o.ProductionStatus,CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.AuditLogs a WHERE a.Module=N'Print Orders' AND a.Action=N'Print order released' AND a.Details LIKE N'PrintOrderId='+CONVERT(NVARCHAR(20),o.PrintOrderId)+N';%') THEN 1 ELSE 0 END AS BIT) AS IsReleased FROM dbo.PrintOrders AS o LEFT JOIN dbo.Clients AS c ON c.ClientId=o.ClientId LEFT JOIN dbo.Materials AS m ON m.MaterialId=o.MaterialId WHERE o.PrintOrderId=@PrintOrderId AND o.BranchId=@BranchId;";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PrintOrderId", SqlDbType.Int).Value = id;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadOrder(reader) : null;
    }

    private static async Task<string?> ReadClientEmailAsync(SqlConnection connection, int clientId, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT EmailAddress FROM dbo.Clients WHERE ClientId=@ClientId AND IsActive=1;", connection);
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value == null || value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.CurrentCulture);
    }

    private async Task<bool> TrySendEmailAsync(string recipientEmail, string subject, string message, CancellationToken cancellationToken)
    {
        var smtpUser = configuration["SmtpUser"];
        var smtpPassword = configuration["SmtpPass"];
        if (string.IsNullOrWhiteSpace(smtpUser) || string.IsNullOrWhiteSpace(smtpPassword)) return false;
        var host = configuration["SmtpHost"];
        if (string.IsNullOrWhiteSpace(host)) host = "smtp.gmail.com";
        if (!int.TryParse(configuration["SmtpPort"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)) port = 587;
        if (port < 1 || port > 65535) throw new InvalidOperationException("SmtpPort must be a valid TCP port number.");
        try
        {
            using var mail = new MailMessage(new MailAddress(smtpUser.Trim()), new MailAddress(recipientEmail.Trim())) { Subject = subject, Body = message, IsBodyHtml = false };
            using var client = new SmtpClient(host, port) { EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network, UseDefaultCredentials = false, Credentials = new NetworkCredential(smtpUser, smtpPassword) };
            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(mail, cancellationToken);
            return true;
        }
        catch (SmtpException)
        {
            return false;
        }
    }

    private static async Task InsertAuditAsync(SqlConnection connection, SqlTransaction transaction, StaffActor actor, string action, string details, CancellationToken cancellationToken, string module = "Print Orders")
    {
        await AuditLogger.LogAsync(connection, transaction, null, actor.BranchId, "Front Desk", actor.Username, module, action, details, cancellationToken);
    }

    private static void AddOrderParameters(SqlCommand command, SavePrintOrderRequest request, string category, string materialName, string status, OrderAmounts amounts)
    {
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = request.ClientId;
        command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = request.MaterialId;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = category;
        command.Parameters.Add("@Specifications", SqlDbType.NVarChar, 1000).Value = request.Width.ToString(CultureInfo.InvariantCulture) + " x " + request.Height.ToString(CultureInfo.InvariantCulture) + " inch " + category + " print";
        command.Parameters.Add("@Width", SqlDbType.Decimal).Value = request.Width;
        command.Parameters.Add("@Height", SqlDbType.Decimal).Value = request.Height;
        command.Parameters.Add("@Quantity", SqlDbType.Int).Value = request.Quantity;
        command.Parameters.Add("@ArtworkNotes", SqlDbType.NVarChar, 500).Value = request.ArtworkNotes.Trim();
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 40).Value = status;
        command.Parameters.Add("@Subtotal", SqlDbType.Decimal).Value = amounts.Subtotal;
        command.Parameters.Add("@Discount", SqlDbType.Decimal).Value = request.Discount;
        command.Parameters.Add("@Total", SqlDbType.Decimal).Value = amounts.Total;
        command.Parameters.Add("@DueDate", SqlDbType.DateTime2).Value = request.DueDate.Date;
    }

    private static ApiErrorResponse? ValidateRequest(SavePrintOrderRequest request)
    {
        if (request.StaffUserId <= 0) return new ApiErrorResponse { Error = "An authenticated Front Desk staff ID is required.", Field = "StaffUserId" };
        if (request.ClientId <= 0) return new ApiErrorResponse { Error = "Select a client before creating the order.", Field = "ClientId" };
        if (request.ServiceId <= 0) return new ApiErrorResponse { Error = "Select an active service before creating the order.", Field = "ServiceId" };
        if (request.MaterialId <= 0) return new ApiErrorResponse { Error = "Select a material before creating the order.", Field = "MaterialId" };
        if (request.Quantity < 1) return new ApiErrorResponse { Error = "Enter a quantity of at least one.", Field = "Quantity" };
        if (string.IsNullOrWhiteSpace(request.ArtworkNotes)) return new ApiErrorResponse { Error = "Enter artwork notes before creating the order.", Field = "ArtworkNotes" };
        if (request.Discount < 0m) return new ApiErrorResponse { Error = "Enter a non-negative discount amount.", Field = "Discount" };
        if (request.DueDate == default) return new ApiErrorResponse { Error = "Select a due date for the print order.", Field = "DueDate" };
        if (string.IsNullOrWhiteSpace(request.Status)) return new ApiErrorResponse { Error = "Select an initial order status.", Field = "Status" };
        if (!new[] { "Queued", "Pending", "Printing", "In Production", "Ready for Pickup", "Completed" }.Contains(request.Status.Trim(), StringComparer.OrdinalIgnoreCase)) return new ApiErrorResponse { Error = "The selected order status is not supported.", Field = "Status" };
        if (request.ArtworkNotes.Trim().Length > 500) return new ApiErrorResponse { Error = "Artwork notes must be 500 characters or fewer.", Field = "ArtworkNotes" };
        return null;
    }

    private static OrderAmounts CalculateAmounts(MaterialOption? material, ServiceOption? service, decimal width, decimal height, decimal quantity, decimal discount)
    {
        var unitPrice = service == null ? material?.UnitCost ?? 0m : service.SellingPrice;
        var area = width * height / 144m;
        var subtotal = service != null && IsDimensionBased(service) ? unitPrice * area * quantity : unitPrice * quantity;
        subtotal = Math.Round(subtotal, 2);
        var appliedDiscount = Math.Min(Math.Max(0m, discount), subtotal);
        return new OrderAmounts(subtotal, Math.Round(Math.Max(0m, subtotal - appliedDiscount), 2));
    }

    private static bool IsDimensionBased(ServiceOption service)
    {
        var description = (service.ServiceName + " " + service.Category).ToLowerInvariant();
        if (new[] { "banner", "tarpaulin", "large format", "large-format", "vinyl", "sticker", "canvas", "poster" }.Any(description.Contains)) return true;
        var unit = (service.UnitOfMeasure ?? string.Empty).Trim();
        return unit.IndexOf("square", StringComparison.OrdinalIgnoreCase) >= 0
            || unit.IndexOf("sq.ft", StringComparison.OrdinalIgnoreCase) >= 0
            || unit.IndexOf("area", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsMaterialCompatible(ServiceOption service, MaterialOption material)
    {
        var category = (service.Category ?? string.Empty).Trim();
        var serviceText = (service.ServiceName + " " + category).ToLowerInvariant();
        var materialText = (material.Category + " " + material.MaterialName).ToLowerInvariant();
        if (new[] { "banner", "tarpaulin", "large format", "large-format" }.Any(serviceText.Contains))
            return new[] { "banner", "tarpaulin", "flex", "vinyl", "canvas" }.Any(materialText.Contains);
        if (new[] { "apparel", "shirt", "t-shirt", "tshirt" }.Any(serviceText.Contains))
            return new[] { "shirt", "apparel", "transfer" }.Any(materialText.Contains);
        if (new[] { "sticker", "vinyl" }.Any(serviceText.Contains))
            return new[] { "sticker", "vinyl", "adhesive" }.Any(materialText.Contains);
        if (new[] { "business card", "cardstock", "card stock" }.Any(serviceText.Contains))
            return new[] { "paper", "cardstock", "card stock" }.Any(materialText.Contains);
        return string.Equals(category, material.Category, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(category) && materialText.Contains(category.ToLowerInvariant()));
    }

    private static MaterialAvailability GetAvailability(MaterialOption? material)
    {
        if (material == null) return new MaterialAvailability("Select material", "#64748B", "#F8FAFC", false);
        var quantity = material.QuantityOnHand.ToString("0.##", CultureInfo.CurrentCulture);
        if (material.QuantityOnHand <= 0m) return new MaterialAvailability("Out of Stock · " + quantity + " " + material.UnitOfMeasure, "#DC2626", "#FEE2E2", true);
        var low = material.QuantityOnHand <= material.ReorderLevel;
        return new MaterialAvailability((low ? "Low Stock · " : "In Stock · ") + quantity + " " + material.UnitOfMeasure,
            low ? "#D97706" : "#16A34A", low ? "#FEF3C7" : "#DCFCE7", false);
    }

    private static PrintOrderDto ReadOrder(SqlDataReader reader)
    {
        return new PrintOrderDto
        {
            PrintOrderId = reader.GetInt32(0), TicketNumber = StringValue(reader, 1), ClientId = IntValue(reader, 2), BranchId = IntValue(reader, 3), MaterialId = IntValue(reader, 4),
            ClientName = StringValue(reader, 5), ClientEmail = StringValue(reader, 6), ProductCategory = StringValue(reader, 7), MaterialType = StringValue(reader, 8), MaterialName = StringValue(reader, 9),
            WidthInches = DecimalValue(reader, 10), HeightInches = DecimalValue(reader, 11), Quantity = IntValue(reader, 12), ArtworkNotes = StringValue(reader, 13), Status = StringValue(reader, 14),
            Subtotal = DecimalValue(reader, 15), DiscountAmount = DecimalValue(reader, 16), TotalAmount = DecimalValue(reader, 17), PaymentStatus = StringValue(reader, 18),
            DueDate = reader.IsDBNull(19) ? null : reader.GetDateTime(19), CreatedAt = reader.IsDBNull(20) ? null : reader.GetDateTime(20), ProductionStatus = StringValue(reader, 21), IsReleased = reader.GetBoolean(22)
        };
    }

    private static IActionResult ApiError(int statusCode, string message)
    {
        return new ObjectResult(new ApiErrorResponse { Error = message }) { StatusCode = statusCode };
    }

    private static bool Contains(string value, string search) { return value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0; }
    private static bool IsArchived(string? status) { return (status ?? string.Empty).StartsWith("Archived|", StringComparison.OrdinalIgnoreCase); }
    private static string RemoveArchivePrefix(string? status) { var value = status ?? string.Empty; return IsArchived(value) ? value["Archived|".Length..] : value; }
    private static bool IsReady(string? value) { return string.Equals(value, "Ready for Pickup", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "ReadyForPickup", StringComparison.OrdinalIgnoreCase); }

    private static string NormalizeStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || new[] { "Pending", "Queued", "PrePress", "OnHoldFileIssue" }.Contains(value, StringComparer.OrdinalIgnoreCase)) return "Queued";
        if (new[] { "In Production", "Printing", "Pre-Press" }.Contains(value, StringComparer.OrdinalIgnoreCase)) return "Printing";
        if (IsReady(value) || string.Equals(value, "Completed", StringComparison.OrdinalIgnoreCase)) return "Complete";
        return value;
    }

    private static string StringValue(SqlDataReader reader, int ordinal) { return reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.CurrentCulture) ?? string.Empty; }
    private static int IntValue(SqlDataReader reader, int ordinal) { return reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture); }
    private static decimal DecimalValue(SqlDataReader reader, int ordinal) { return reader.IsDBNull(ordinal) ? 0m : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture); }

    private sealed record StaffActor(int StaffUserId, string Username, int BranchId);
    private sealed record OrderAmounts(decimal Subtotal, decimal Total);
    private sealed record MaterialAvailability(string Text, string ForeColor, string BackColor, bool OutOfStock);

    public sealed class PrintOrdersQueueResponse
    {
        public List<PrintOrderDto> Orders { get; set; } = new();
        public PrintOrdersCountResponse Counts { get; set; } = new();
        public string ShowingText { get; set; } = string.Empty;
    }

    public sealed class PrintOrdersCountResponse
    {
        public int AllCount { get; set; }
        public int QueuedCount { get; set; }
        public int PrintingCount { get; set; }
        public int CompleteCount { get; set; }
        public int ReadyCount { get; set; }
        public int ArchivedCount { get; set; }
        public int DueTodayCount { get; set; }
    }

    public sealed class PrintOrderDto
    {
        public int PrintOrderId { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public int ClientId { get; set; }
        public int BranchId { get; set; }
        public int MaterialId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string ClientEmail { get; set; } = string.Empty;
        public string ProductCategory { get; set; } = string.Empty;
        public string MaterialType { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public decimal WidthInches { get; set; }
        public decimal HeightInches { get; set; }
        public int Quantity { get; set; }
        public string ArtworkNotes { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string ProductionStatus { get; set; } = string.Empty;
        public bool IsReleased { get; set; }
    }

    public sealed class ReleaseOrderRequest { public int StaffUserId { get; set; } }

    public sealed class ClientOption
    {
        public int ClientId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string MiddleName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public sealed class MaterialOption
    {
        public int MaterialId { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal UnitCost { get; set; }
        public decimal QuantityOnHand { get; set; }
        public decimal ReorderLevel { get; set; }
    }

    public sealed class ServiceOption
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal SellingPrice { get; set; }
        public decimal MaterialCost { get; set; }
    }

    public sealed class PricePreview
    {
        public decimal Subtotal { get; set; }
        public decimal Total { get; set; }
        public string AvailabilityText { get; set; } = string.Empty;
        public string AvailabilityForeColor { get; set; } = string.Empty;
        public string AvailabilityBackColor { get; set; } = string.Empty;
        public bool OutOfStock { get; set; }
    }

    public sealed class SavePrintOrderRequest
    {
        public int ClientId { get; set; }
        public int ServiceId { get; set; }
        public int MaterialId { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }
        public int Quantity { get; set; }
        public string ArtworkNotes { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public decimal Discount { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsArchived { get; set; }
        public int StaffUserId { get; set; }
    }

    public sealed class ArchivePrintOrderRequest
    {
        public bool Archived { get; set; }
        public int StaffUserId { get; set; }
    }

    public sealed class PickupNotificationRequest
    {
        public int StaffUserId { get; set; }
    }

    public sealed class ApiErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public string? Field { get; set; }
        public bool Duplicate { get; set; }
    }
}
