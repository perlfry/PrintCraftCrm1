using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.FrontDesk;

[ApiController]
[Route("api/frontdesk/inquiries")]
public sealed class InquiriesQuotesController : ControllerBase
{
    private readonly IConfiguration configuration;

    public InquiriesQuotesController(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

    [HttpGet("lookups")]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            var categories = new List<string>();
            await using (var command = new SqlCommand("SELECT DISTINCT sc.Category FROM dbo.ServiceCatalog AS sc WHERE sc.IsActive=1 AND NULLIF(LTRIM(RTRIM(sc.Category)),N'') IS NOT NULL ORDER BY sc.Category", connection))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) categories.Add(reader.GetString(0));

            var clients = new List<ClientOption>();
            const string clientSql = "SELECT c.ClientId,LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS DisplayName,c.CompanyName FROM dbo.Clients AS c WHERE c.IsActive=1 ORDER BY c.FirstName,c.LastName";
            await using (var command = new SqlCommand(clientSql, connection))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) clients.Add(new ClientOption { ClientId = reader.GetInt32(0), DisplayName = reader.GetString(1), CompanyName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2) });

            var materials = new List<MaterialOption>();
            const string materialSql = "SELECT MaterialId,MaterialName,Category,UnitCost FROM dbo.Materials WHERE IsActive=1 ORDER BY MaterialName";
            await using (var command = new SqlCommand(materialSql, connection))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) materials.Add(new MaterialOption { MaterialId = reader.GetInt32(0), MaterialName = reader.GetString(1), Category = reader.GetString(2), UnitCost = reader.GetDecimal(3) });

            return Ok(new InquiryLookups { Categories = categories, Clients = clients, Materials = materials });
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetInquiries([FromQuery] string? search, [FromQuery] int archiveMode = 0, [FromQuery] int dateMode = 0, [FromQuery] string? category = null, CancellationToken cancellationToken = default)
    {
        if (archiveMode < 0 || archiveMode > 2) return Problem(statusCode: 400, title: "Invalid archive filter", detail: "archiveMode must be 0 (active), 1 (archived), or 2 (all).");
        if (dateMode < 0 || dateMode > 2) return Problem(statusCode: 400, title: "Invalid date filter", detail: "dateMode must be 0 (this month), 1 (last 30 days), or 2 (all time).");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            var cutoff = dateMode == 2 ? (DateTime?)null : dateMode == 1 ? DateTime.Today.AddDays(-30) : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            const string sql = @"
SELECT e.EnquiryId,e.EnquiryCode,e.ClientId,
       LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS DisplayName,
       c.CompanyName,e.ProductCategory,e.Specifications,e.EstimatedCost,e.Status,e.FollowUpDate,e.CreatedAt,e.IsArchived
FROM dbo.Enquiries AS e
LEFT JOIN dbo.Clients AS c ON c.ClientId=e.ClientId
 WHERE e.BranchId=@BranchId AND (@ArchiveMode=2 OR (@ArchiveMode=0 AND e.IsArchived=0) OR (@ArchiveMode=1 AND e.IsArchived=1))
  AND (@Search=N'' OR c.FirstName LIKE @Search OR c.MiddleName LIKE @Search OR c.LastName LIKE @Search OR c.CompanyName LIKE @Search OR e.ProductCategory LIKE @Search OR e.Status LIKE @Search OR e.Specifications LIKE @Search OR e.EnquiryCode LIKE @Search)
  AND (@Category=N'' OR e.ProductCategory=@Category)
  AND (@Cutoff IS NULL OR e.CreatedAt>=@Cutoff)
ORDER BY e.CreatedAt DESC";
            var rows = new List<InquiryRecord>();
            await using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
                command.Parameters.Add("@ArchiveMode", SqlDbType.Int).Value = archiveMode;
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = string.IsNullOrEmpty(search) ? string.Empty : "%" + search + "%";
                command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = category ?? string.Empty;
                command.Parameters.Add("@Cutoff", SqlDbType.DateTime2).Value = cutoff.HasValue ? cutoff.Value : DBNull.Value;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var record = new InquiryRecord
                    {
                        EnquiryId = reader.GetInt32(0),
                        EnquiryCode = reader.GetString(1),
                        ClientId = reader.GetInt32(2),
                        DisplayName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                        CompanyName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                        ProductCategory = reader.GetString(5),
                        Specifications = reader.GetString(6),
                        EstimatedCost = reader.GetDecimal(7),
                        Status = reader.GetString(8),
                        FollowUpDate = reader.IsDBNull(9) ? null : reader.GetDateTime(9).ToString("o", CultureInfo.InvariantCulture),
                        CreatedAt = reader.GetDateTime(10).ToString("o", CultureInfo.InvariantCulture),
                        IsArchived = reader.GetBoolean(11)
                    };
                    record.BoardStage = StageFor(record.Status);
                    rows.Add(record);
                }
            }
            return Ok(new InquiryListResponse
            {
                Rows = rows,
                NewInquiries = rows.Where(row => row.BoardStage == "New").ToList(),
                QuotedInquiries = rows.Where(row => row.BoardStage == "Quoted").ToList(),
                FollowUpInquiries = rows.Where(row => row.BoardStage == "Follow-Up").ToList()
            });
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpGet("estimate")]
    public async Task<IActionResult> Estimate([FromQuery] int materialId, [FromQuery] string? quantity, CancellationToken cancellationToken)
    {
        var numberText = (quantity ?? string.Empty).Split(' ')[0].Replace(",", string.Empty, StringComparison.Ordinal);
        if (materialId <= 0 || !int.TryParse(numberText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var units))
            return Problem(statusCode: 400, title: "Invalid estimate", detail: "Choose a valid active material and quantity.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
            if (actor == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            await using var command = new SqlCommand("SELECT UnitCost FROM dbo.Materials WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1", connection);
            command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = materialId;
            command.Parameters.Add("@BranchId", SqlDbType.Int).Value = actor.BranchId;
            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result == null || result == DBNull.Value) return Problem(statusCode: 404, title: "Material unavailable", detail: "The selected material is no longer active.");
            return Ok(new EstimateResponse { Amount = Convert.ToDecimal(result, CultureInfo.InvariantCulture) * units });
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ValidateInquiry([FromBody] InquiryMutationRequest request, CancellationToken cancellationToken)
    {
        var validation = ValidateFields(request);
        if (validation != null) return Problem(statusCode: 400, title: validation.Title, detail: validation.Message);
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            var staff = await FrontDeskBranchScope.FromStaffIdAsync(connection, null, request.StaffUserId, cancellationToken);
            if (staff == null) return Unauthorized(new { error = "An active Front Desk staff account is required." });
            var missing = await ValidateSelections(connection, request, staff.BranchId, cancellationToken);
            return missing == null ? NoContent() : Problem(statusCode: 400, title: missing.Title, detail: missing.Message);
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateInquiry([FromBody] InquiryMutationRequest request, CancellationToken cancellationToken)
    {
        var validation = ValidateFields(request);
        if (validation != null) return Problem(statusCode: 400, title: validation.Title, detail: validation.Message);
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var selectionError = await ValidateSelections(connection, request, staff.BranchId, cancellationToken, transaction);
            if (selectionError != null) return Problem(statusCode: 400, title: selectionError.Title, detail: selectionError.Message);
            var duplicate = await IsDuplicate(connection, transaction, request, 0, staff.BranchId, cancellationToken);
            if (duplicate) return Problem(statusCode: 409, title: "Duplicate inquiry", detail: "An active inquiry with these client and print specifications already exists for today.");
            var specifications = BuildSpecifications(request);
            var code = "ENQ-" + Guid.NewGuid().ToString("N")[..20].ToUpperInvariant();
            const string sql = @"INSERT dbo.Enquiries (EnquiryCode,ClientId,ProductCategory,Specifications,EstimatedCost,Status,FollowUpDate,CreatedAt,BranchId)
VALUES (@Code,@ClientId,@Category,@Specifications,@EstimatedCost,@Status,@FollowUpDate,SYSUTCDATETIME(),@BranchId);
SELECT CONVERT(int,SCOPE_IDENTITY());";
            int id;
            await using (var command = new SqlCommand(sql, connection, transaction))
            {
                AddInquiryParameters(command, request, specifications);
                command.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = staff.BranchId;
                id = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }
            await InsertAudit(connection, transaction, staff, "Enquiry created", "EnquiryId=" + id.ToString(CultureInfo.InvariantCulture) + "; ClientId=" + request.ClientId.ToString(CultureInfo.InvariantCulture) + "; Category=" + request.Category, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Created($"/api/frontdesk/inquiries/{id}", new MutationResponse { EnquiryId = id, EnquiryCode = code });
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateInquiry(int id, [FromBody] InquiryMutationRequest request, CancellationToken cancellationToken)
    {
        var validation = ValidateFields(request);
        if (id <= 0) return Problem(statusCode: 400, title: "Invalid inquiry", detail: "Inquiry ID must be positive.");
        if (validation != null) return Problem(statusCode: 400, title: validation.Title, detail: validation.Message);
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var selectionError = await ValidateSelections(connection, request, staff.BranchId, cancellationToken, transaction);
            if (selectionError != null) return Problem(statusCode: 400, title: selectionError.Title, detail: selectionError.Message);
            if (await IsDuplicate(connection, transaction, request, id, staff.BranchId, cancellationToken)) return Problem(statusCode: 409, title: "Duplicate inquiry", detail: "An active inquiry with these client and print specifications already exists for today.");
            const string sql = "UPDATE dbo.Enquiries SET ClientId=@ClientId,ProductCategory=@Category,Specifications=@Specifications,EstimatedCost=@EstimatedCost,Status=@Status,FollowUpDate=@FollowUpDate WHERE EnquiryId=@Id AND BranchId=@BranchId";
            await using (var command = new SqlCommand(sql, connection, transaction))
            {
                AddInquiryParameters(command, request, BuildSpecifications(request));
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = staff.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) == 0) return NotFound(new { message = "The inquiry was not found." });
            }
            await InsertAudit(connection, transaction, staff, "Enquiry updated", "EnquiryId=" + id.ToString(CultureInfo.InvariantCulture), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new MutationResponse { EnquiryId = id });
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpPatch("{id:int}/archive")]
    public async Task<IActionResult> SetArchived(int id, [FromBody] ArchiveInquiryRequest request, CancellationToken cancellationToken)
    {
        if (id <= 0) return Problem(statusCode: 400, title: "Invalid inquiry", detail: "Inquiry ID must be positive.");
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            await using (var command = new SqlCommand("UPDATE dbo.Enquiries SET IsArchived=@Archived WHERE EnquiryId=@Id AND BranchId=@BranchId", connection, transaction))
            {
                command.Parameters.Add("@Archived", SqlDbType.Bit).Value = request.IsArchived;
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = staff.BranchId;
                if (await command.ExecuteNonQueryAsync(cancellationToken) == 0) return NotFound(new { message = "The inquiry was not found." });
            }
            await InsertAudit(connection, transaction, staff, request.IsArchived ? "Enquiry archived" : "Enquiry restored", "EnquiryId=" + id.ToString(CultureInfo.InvariantCulture), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    [HttpPost("{id:int}/convert")]
    public async Task<IActionResult> ConvertInquiry(int id, [FromBody] InquiryMutationRequest request, CancellationToken cancellationToken)
    {
        if (id <= 0) return Problem(statusCode: 400, title: "Invalid inquiry", detail: "Inquiry ID must be positive.");
        var validation = ValidateFields(request);
        if (validation != null) return Problem(statusCode: 400, title: validation.Title, detail: validation.Message);
        try
        {
            await using var connection = await OpenTenantConnection(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var staff = await GetStaff(connection, transaction, request.StaffUserId, cancellationToken);
            if (staff == null) return Problem(statusCode: 401, title: "Staff authentication required", detail: "An active authenticated Front Desk staff account is required.");
            var selectionError = await ValidateSelections(connection, request, staff.BranchId, cancellationToken, transaction);
            if (selectionError != null) return Problem(statusCode: 400, title: selectionError.Title, detail: selectionError.Message);
            const string readSql = "SELECT ClientId,ProductCategory,Specifications,EstimatedCost FROM dbo.Enquiries WITH (UPDLOCK,ROWLOCK) WHERE EnquiryId=@Id AND BranchId=@BranchId AND Status<>'Converted' AND IsArchived=0";
            int clientId;
            string category;
            string specifications;
            decimal cost;
            await using (var command = new SqlCommand(readSql, connection, transaction))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = staff.BranchId;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return Problem(statusCode: 409, title: "Inquiry cannot be converted", detail: "The inquiry is missing, archived, or has already been converted.");
                clientId = reader.GetInt32(0);
                category = reader.GetString(1);
                specifications = reader.GetString(2);
                cost = reader.GetDecimal(3);
            }
            var ticket = "PC-" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant();
            if (!TryParseQuantity(request.Quantity, out var quantity)) return Problem(statusCode: 400, title: "Numeric quantity required", detail: "Enter a numeric quantity before converting this quote to a production order.");
            var materialUnit = await ReadMaterialUnitAsync(connection, transaction, request.MaterialId, staff.BranchId, cancellationToken);
            if (materialUnit == null) return Problem(statusCode: 400, title: "Material unavailable", detail: "Select an active material assigned to this branch before converting the quote.");
            var dimensions = ParsePrintDimensions(specifications);
            var usage = MaterialStockLedger.CalculateUsage(materialUnit, dimensions.Width, dimensions.Height, quantity);
            if (usage <= 0m) return Problem(statusCode: 400, title: "Print size required", detail: "Enter a numeric print size for this area-based material before converting the quote.");
            try { await MaterialStockLedger.EnsureAvailableAsync(connection, transaction, staff.BranchId, request.MaterialId, usage, cancellationToken); }
            catch (InvalidOperationException exception) { return Problem(statusCode: 409, title: "Insufficient branch stock", detail: exception.Message); }
            const string orderSql = @"INSERT dbo.PrintOrders (TicketNumber,ClientId,MaterialId,ProductCategory,Specifications,WidthInches,HeightInches,Quantity,ArtworkNotes,Status,Subtotal,DiscountAmount,TotalAmount,PaymentStatus,DueDate,CreatedAt,BranchId,ProductionStatus)
VALUES (@Ticket,@ClientId,@MaterialId,@Category,@Specifications,@Width,@Height,@Quantity,@Notes,N'Queued',@Cost,0,@Cost,N'Unpaid',DATEADD(day,7,SYSUTCDATETIME()),SYSUTCDATETIME(),@BranchId,N'Queued');
DECLARE @PrintOrderId int=CONVERT(int,SCOPE_IDENTITY());
UPDATE dbo.Enquiries SET Status=N'Converted' WHERE EnquiryId=@Id AND BranchId=@BranchId;
SELECT @PrintOrderId;";
            int printOrderId;
            await using (var command = new SqlCommand(orderSql, connection, transaction))
            {
                command.Parameters.Add("@Ticket", SqlDbType.NVarChar, 50).Value = ticket;
                command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
                command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = request.MaterialId;
                command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = category;
                command.Parameters.Add("@Specifications", SqlDbType.NVarChar, 1000).Value = specifications;
                command.Parameters.Add("@Width", SqlDbType.Decimal).Value = dimensions.Width;
                command.Parameters.Add("@Height", SqlDbType.Decimal).Value = dimensions.Height;
                command.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
                command.Parameters.Add("@Notes", SqlDbType.NVarChar, 500).Value = "Converted from inquiry by " + staff.DisplayName;
                command.Parameters.Add("@Cost", SqlDbType.Decimal).Value = cost;
                command.Parameters["@Cost"].Precision = 18;
                command.Parameters["@Cost"].Scale = 2;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = staff.BranchId;
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                printOrderId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }
            await MaterialStockLedger.ConsumeForOrderAsync(connection, transaction, printOrderId, staff.BranchId, request.MaterialId, usage, ticket, staff.Username, cancellationToken);
            await InsertAudit(connection, transaction, staff, "Enquiry converted to print order", "EnquiryId=" + id.ToString(CultureInfo.InvariantCulture) + "; Ticket=" + ticket, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new MutationResponse { EnquiryId = id, TicketNumber = ticket });
        }
        catch (Exception exception)
        {
            return DatabaseFailure(exception);
        }
    }

    private async Task<SqlConnection> OpenTenantConnection(CancellationToken cancellationToken)
    {
        var header = Request.Headers["X-Company-Id"].FirstOrDefault();
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        if (!string.IsNullOrWhiteSpace(header) && (!int.TryParse(header, NumberStyles.None, CultureInfo.InvariantCulture, out companyId) || companyId <= 0))
            throw new RequestException(400, "Invalid company header", "X-Company-Id must be a positive integer.");
        var configuredMaster = configuration.GetConnectionString("PrintCraft_local");
        if (string.IsNullOrWhiteSpace(configuredMaster)) throw new InvalidOperationException("ConnectionStrings:PrintCraft_local is not configured.");
        var master = DatabaseBootstrapper.BuildMasterConnectionString(configuredMaster);
        var tenant = DatabaseBootstrapper.ResolveTenantConnectionString(master, companyId);
        var connection = new SqlConnection(tenant);
        try { await connection.OpenAsync(cancellationToken); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    private static ValidationError? ValidateFields(InquiryMutationRequest request)
    {
        if (request.ClientId <= 0) return new("Client required", "Select a client before saving the inquiry.");
        if (string.IsNullOrWhiteSpace(request.Category)) return new("Product category required", "Select a product category before saving the inquiry.");
        if (request.MaterialId <= 0) return new("Material required", "Select a material before saving the inquiry.");
        if (string.IsNullOrWhiteSpace(request.Specification)) return new("Print size / finish required", "Select a print size or finish before saving the inquiry.");
        if (string.IsNullOrWhiteSpace(request.Quantity)) return new("Quantity required", "Select a quantity before saving the inquiry.");
        if (request.EstimatedCost <= 0m) return new("Estimated total required", "Enter an estimated total greater than zero.");
        if (request.EstimatedCost > 100000000m) return new("Invalid estimated total", "Estimated total exceeds the supported limit.");
        if (request.Status is not ("New" or "Quoted" or "Follow-Up" or "Converted")) return new("Invalid status", "Select a supported inquiry status.");
        if (!string.IsNullOrWhiteSpace(request.FollowUpDate) && !DateTime.TryParse(request.FollowUpDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
            return new("Invalid follow-up date", "Enter a valid follow-up date.");
        if (request.StaffUserId <= 0) return new("Staff authentication required", "An authenticated staff user ID is required.");
        return null;
    }

    private static async Task<ValidationError?> ValidateSelections(SqlConnection connection, InquiryMutationRequest request, int branchId, CancellationToken cancellationToken, SqlTransaction? transaction = null)
    {
        const string sql = @"SELECT
CASE WHEN EXISTS (SELECT 1 FROM dbo.Clients WHERE ClientId=@ClientId AND IsActive=1) THEN 1 ELSE 0 END,
CASE WHEN EXISTS (SELECT 1 FROM dbo.Materials WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1) THEN 1 ELSE 0 END";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = request.ClientId;
        command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = request.MaterialId;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return new("Inquiry selection invalid", "The selected client or material is unavailable.");
        if (!Convert.ToBoolean(reader.GetValue(0), CultureInfo.InvariantCulture)) return new("Client unavailable", "The selected client is no longer active.");
        if (!Convert.ToBoolean(reader.GetValue(1), CultureInfo.InvariantCulture)) return new("Material unavailable", "The selected material is no longer active.");
        return null;
    }

    private static async Task<string?> ReadMaterialUnitAsync(SqlConnection connection, SqlTransaction transaction, int materialId, int branchId, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT UnitOfMeasure FROM dbo.Materials WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1;", connection, transaction);
        command.Parameters.Add("@MaterialId", SqlDbType.Int).Value = materialId;
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value == null || value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    }

    private static bool TryParseQuantity(string value, out int quantity)
    {
        var match = Regex.Match(value ?? string.Empty, @"\d[\d,]*");
        return int.TryParse(match.Value.Replace(",", string.Empty, StringComparison.Ordinal), NumberStyles.None, CultureInfo.InvariantCulture, out quantity) && quantity > 0;
    }

    private static (decimal Width, decimal Height) ParsePrintDimensions(string specifications)
    {
        var match = Regex.Match(specifications ?? string.Empty, @"(?<width>\d+(?:\.\d+)?)\s*x\s*(?<height>\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
        if (match.Success && decimal.TryParse(match.Groups["width"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var width) && decimal.TryParse(match.Groups["height"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var height))
            return (width, height);
        var normalized = (specifications ?? string.Empty).Trim();
        if (normalized.StartsWith("A4", StringComparison.OrdinalIgnoreCase)) return (8.27m, 11.69m);
        if (normalized.StartsWith("A5", StringComparison.OrdinalIgnoreCase)) return (5.83m, 8.27m);
        if (normalized.StartsWith("A3", StringComparison.OrdinalIgnoreCase)) return (11.69m, 16.54m);
        return (0m, 0m);
    }

    private static async Task<bool> IsDuplicate(SqlConnection connection, SqlTransaction transaction, InquiryMutationRequest request, int ignoreId, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT COUNT(1) FROM dbo.Enquiries WITH (UPDLOCK,HOLDLOCK)
WHERE BranchId=@BranchId AND EnquiryId<>@IgnoreId AND IsArchived=0 AND Status<>N'Converted' AND ClientId=@ClientId
AND ProductCategory=@Category AND Specifications=@Specifications AND CONVERT(date,CreatedAt)=CONVERT(date,GETDATE())";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
        command.Parameters.Add("@IgnoreId", SqlDbType.Int).Value = ignoreId;
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = request.ClientId;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = request.Category.Trim();
        command.Parameters.Add("@Specifications", SqlDbType.NVarChar, 1000).Value = BuildSpecifications(request);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<StaffIdentity?> GetStaff(SqlConnection connection, SqlTransaction transaction, int staffUserId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT s.StaffUserId,s.Username,s.RoleName,
LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))) AS DisplayName,u.BranchId
FROM dbo.StaffUsers s INNER JOIN dbo.Users u ON u.Username=s.Username
INNER JOIN dbo.Branches b ON b.BranchId=u.BranchId
WHERE s.StaffUserId=@Id AND s.IsActive=1 AND u.IsActive=1 AND b.Status=N'Active'
AND s.RoleName IN(N'Front Desk',N'FrontDesk') AND u.Role IN(N'Front Desk',N'FrontDesk')";
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = staffUserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new StaffIdentity(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetInt32(4));
    }

    private static async Task InsertAudit(SqlConnection connection, SqlTransaction transaction, StaffIdentity staff, string action, string details, CancellationToken cancellationToken)
    {
        await AuditLogger.LogAsync(connection, transaction, null, staff.BranchId, staff.Role, staff.Username, "Inquiries & Quotes", action, details, cancellationToken);
    }

    private static void AddInquiryParameters(SqlCommand command, InquiryMutationRequest request, string specifications)
    {
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = request.ClientId;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = request.Category.Trim();
        command.Parameters.Add("@Specifications", SqlDbType.NVarChar, 1000).Value = specifications;
        var cost = command.Parameters.Add("@EstimatedCost", SqlDbType.Decimal);
        cost.Precision = 18;
        cost.Scale = 2;
        cost.Value = request.EstimatedCost;
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = request.Status;
        command.Parameters.Add("@FollowUpDate", SqlDbType.DateTime2).Value = ParseDate(request.FollowUpDate) is DateTime date ? date : DBNull.Value;
    }

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }

    private static string BuildSpecifications(InquiryMutationRequest request)
    {
        return string.Join(" | ", new[] { request.Specification.Trim(), request.Quantity.Trim(), request.Material.Trim() });
    }

    private static string StageFor(string status)
    {
        if (string.IsNullOrWhiteSpace(status) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase)) return "New";
        if (string.Equals(status, "Quoted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase)) return "Quoted";
        if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase)) return "Follow-Up";
        return string.Empty;
    }

    private IActionResult DatabaseFailure(Exception exception)
    {
        if (exception is RequestException requestException) return Problem(statusCode: requestException.StatusCode, title: requestException.Title, detail: requestException.Message);
        return Problem(statusCode: 500, title: "Inquiry service operation failed", detail: exception.Message);
    }

    private sealed record ValidationError(string Title, string Message);
    private sealed record StaffIdentity(int StaffUserId, string Username, string Role, string DisplayName, int BranchId);
    private sealed class RequestException : Exception
    {
        public int StatusCode { get; }
        public string Title { get; }
        public RequestException(int statusCode, string title, string message) : base(message) { StatusCode = statusCode; Title = title; }
    }
}

public sealed class InquiryLookups
{
    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
    public IReadOnlyList<ClientOption> Clients { get; set; } = Array.Empty<ClientOption>();
    public IReadOnlyList<MaterialOption> Materials { get; set; } = Array.Empty<MaterialOption>();
}

public sealed class ClientOption
{
    public int ClientId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
}

public sealed class MaterialOption
{
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal UnitCost { get; set; }
}

public sealed class InquiryRecord
{
    public int EnquiryId { get; set; }
    public string EnquiryCode { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ProductCategory { get; set; } = string.Empty;
    public string Specifications { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? FollowUpDate { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public bool IsArchived { get; set; }
    public string BoardStage { get; set; } = string.Empty;
}

public sealed class InquiryListResponse
{
    public IReadOnlyList<InquiryRecord> Rows { get; set; } = Array.Empty<InquiryRecord>();
    public IReadOnlyList<InquiryRecord> NewInquiries { get; set; } = Array.Empty<InquiryRecord>();
    public IReadOnlyList<InquiryRecord> QuotedInquiries { get; set; } = Array.Empty<InquiryRecord>();
    public IReadOnlyList<InquiryRecord> FollowUpInquiries { get; set; } = Array.Empty<InquiryRecord>();
}

public sealed class EstimateResponse
{
    public decimal Amount { get; set; }
}

public sealed class InquiryMutationRequest
{
    public int ClientId { get; set; }
    public string Category { get; set; } = string.Empty;
    public int MaterialId { get; set; }
    public string Material { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty;
    public string Quantity { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? FollowUpDate { get; set; }
    public int StaffUserId { get; set; }
}

public sealed class ArchiveInquiryRequest
{
    public bool IsArchived { get; set; }
    public int StaffUserId { get; set; }
}

public sealed class MutationResponse
{
    public int EnquiryId { get; set; }
    public string? EnquiryCode { get; set; }
    public string? TicketNumber { get; set; }
}
