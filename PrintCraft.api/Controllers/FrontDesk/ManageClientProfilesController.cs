using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.FrontDesk;

[ApiController]
[Route("api/frontdesk/client-profiles")]
public sealed class ManageClientProfilesController : ControllerBase
{
    private readonly string masterConnectionString;

    public ManageClientProfilesController(IConfiguration configuration)
    {
        masterConnectionString = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
    }

    [HttpGet("tiers")]
    public async Task<IActionResult> GetClientTiers(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            const string sql = "SELECT TierId,TierName,DiscountRate,PointsMultiplier,EligibleServices FROM dbo.ClientTiers WHERE IsActive=1 ORDER BY MinAnnualSpend,TierId;";
            var tiers = new List<ClientTierOption> { new() { TierId = 0, TierName = "Standard", DiscountRate = 0, PointsMultiplier = 1, EligibleServices = "All services" } };
            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) tiers.Add(new ClientTierOption { TierId = reader.GetInt32(0), TierName = Text(reader, 1), DiscountRate = reader.GetDecimal(2), PointsMultiplier = reader.GetDecimal(3), EligibleServices = Text(reader, 4) });
            return Ok(tiers);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client tiers could not be loaded", detail: exception.Message);
        }
    }

    [HttpGet("metrics")]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            const string sql = @"SELECT COUNT(1),SUM(CASE WHEN IsActive=1 THEN 1 ELSE 0 END),
SUM(CASE WHEN CreatedAt>=@MonthStart AND CreatedAt<@NextMonth THEN 1 ELSE 0 END)
FROM dbo.Clients;";
            await using var command = new SqlCommand(sql, connection);
            var now = DateTime.Now;
            command.Parameters.Add("@MonthStart", SqlDbType.DateTime2).Value = new DateTime(now.Year, now.Month, 1);
            command.Parameters.Add("@NextMonth", SqlDbType.DateTime2).Value = new DateTime(now.Year, now.Month, 1).AddMonths(1);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return Problem(statusCode: 500, title: "Client metrics could not be loaded.");
            return Ok(new ClientMetricsResponse
            {
                Total = reader.GetInt32(0),
                Active = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                NewThisMonth = reader.IsDBNull(2) ? 0 : reader.GetInt32(2)
            });
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client metrics service operation failed", detail: exception.Message);
        }
    }

    [HttpGet("directory")]
    public async Task<IActionResult> GetDirectory([FromQuery] string? search, [FromQuery] int status = 0, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            const string sql = @"SELECT c.ClientId,c.ClientCode,c.FirstName,c.MiddleName,c.LastName,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS DisplayName,
ISNULL(c.CompanyName,N'') AS CompanyName,ISNULL(c.ContactNumber,N'') AS ContactNumber,
ISNULL(c.EmailAddress,N'') AS EmailAddress,ISNULL(c.Address,N'') AS Address,c.LoyaltyPoints,COALESCE(assigned.TierId,earned.TierId,0) TierId,COALESCE(assigned.TierName,earned.TierName,N'Standard') TierName,c.IsActive,c.CreatedAt,
CASE WHEN NULLIF(LTRIM(RTRIM(c.CompanyName)),N'') IS NULL THEN N'Individual' ELSE N'Business' END AS ClientType,
orders.LastOrder,orders.OrderCount,
CASE WHEN c.IsActive=1 THEN N'Active' ELSE N'Archived' END AS ClientStatus
FROM dbo.Clients AS c
OUTER APPLY (SELECT MAX(o.CreatedAt) AS LastOrder,COUNT(1) AS OrderCount FROM dbo.PrintOrders AS o WHERE o.ClientId=c.ClientId) AS orders
OUTER APPLY (SELECT ISNULL(SUM(o.TotalAmount),0) LifetimeSpend FROM dbo.PrintOrders o WHERE o.ClientId=c.ClientId) spend
LEFT JOIN dbo.ClientTiers assigned ON assigned.TierId=c.TierId AND assigned.IsActive=1
OUTER APPLY(SELECT TOP(1) t.TierId,t.TierName FROM dbo.ClientTiers t WHERE t.IsActive=1 AND t.MinAnnualSpend<=spend.LifetimeSpend ORDER BY t.MinAnnualSpend DESC,t.TierId DESC) earned
WHERE (@Status=2 OR (@Status=0 AND c.IsActive=1) OR (@Status=1 AND c.IsActive=0))
AND (@Search=N'' OR LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) LIKE @SearchPattern OR c.CompanyName LIKE @SearchPattern OR c.ContactNumber LIKE @SearchPattern OR c.EmailAddress LIKE @SearchPattern)
ORDER BY c.FirstName,c.LastName;";
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@Status", SqlDbType.Int).Value = status is >= 0 and <= 2 ? status : 0;
            var term = search?.Trim() ?? string.Empty;
            command.Parameters.Add("@Search", SqlDbType.NVarChar, 300).Value = term;
            command.Parameters.Add("@SearchPattern", SqlDbType.NVarChar, 302).Value = string.IsNullOrEmpty(term) ? string.Empty : "%" + term + "%";
            var clients = new List<ClientDirectoryRecord>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                clients.Add(new ClientDirectoryRecord
                {
                    ClientId = reader.GetInt32(0), ClientCode = Text(reader, 1), FirstName = Text(reader, 2), MiddleName = Text(reader, 3), LastName = Text(reader, 4),
                    DisplayName = Text(reader, 5), CompanyName = Text(reader, 6), ContactNumber = Text(reader, 7), EmailAddress = Text(reader, 8), Address = Text(reader, 9),
                    LoyaltyPoints = reader.GetInt32(10), TierId = reader.IsDBNull(11) ? 0 : reader.GetInt32(11), TierName = Text(reader, 12), IsActive = reader.GetBoolean(13), CreatedAt = NullableDate(reader, 14), ClientType = Text(reader, 15),
                    LastOrder = NullableDate(reader, 16), OrderCount = reader.GetInt32(17), ClientStatus = Text(reader, 18)
                });
            return Ok(clients);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client directory service operation failed", detail: exception.Message);
        }
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ValidateClient([FromBody] ClientProfileRequest request, [FromQuery] int ignoredClientId = 0, CancellationToken cancellationToken = default)
    {
        var validation = Validate(request);
        if (!validation.IsValid) return Ok(validation);
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            validation.Duplicate = await IsDuplicateAsync(connection, request, ignoredClientId, cancellationToken);
            return Ok(validation);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client validation service operation failed", detail: exception.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateClient([FromBody] ClientProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var canUseActions = await CanUseActionsAsync(connection, cancellationToken);
            var validation = Validate(request);
            if (!validation.IsValid) return BadRequest(validation);
            if (await IsDuplicateAsync(connection, request, 0, cancellationToken))
                return Conflict(new ClientValidationResponse { IsValid = false, Duplicate = true, Message = "A client with the same name, email, or contact number already exists." });
            if (canUseActions && !await IsTierAvailableAsync(connection, request.TierId, cancellationToken)) return BadRequest(new ClientApiErrorResponse { Error = "The selected client tier is no longer active. Refresh the tier list and try again." });
            if (!canUseActions) request.TierId = null;
            const string sql = @"INSERT dbo.Clients (ClientCode,FirstName,MiddleName,LastName,CompanyName,ContactNumber,EmailAddress,Address,LoyaltyPoints,TierId,IsActive,CreatedAt)
VALUES (@ClientCode,@FirstName,NULLIF(@MiddleName,N''),@LastName,@CompanyName,@ContactNumber,@EmailAddress,@Address,0,@TierId,1,SYSUTCDATETIME());
SELECT CONVERT(int,SCOPE_IDENTITY());";
            await using var command = new SqlCommand(sql, connection);
            AddClientParameters(command, request);
            command.Parameters.Add("@ClientCode", SqlDbType.NVarChar, 50).Value = "CL-" + Guid.NewGuid().ToString("N").Substring(0, 20).ToUpperInvariant();
            var clientId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            return Ok(new ClientMutationResponse { ClientId = clientId });
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client profile could not be created", detail: exception.Message);
        }
    }

    [HttpPut("{clientId:int}")]
    public async Task<IActionResult> UpdateClient(int clientId, [FromBody] ClientProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var canUseActions = await CanUseActionsAsync(connection, cancellationToken);
            var validation = Validate(request);
            if (!validation.IsValid) return BadRequest(validation);
            if (await IsDuplicateAsync(connection, request, clientId, cancellationToken))
                return Conflict(new ClientValidationResponse { IsValid = false, Duplicate = true, Message = "A client with the same name, email, or contact number already exists." });
            if (canUseActions && !await IsTierAvailableAsync(connection, request.TierId, cancellationToken)) return BadRequest(new ClientApiErrorResponse { Error = "The selected client tier is no longer active. Refresh the tier list and try again." });
            const string sql = @"UPDATE dbo.Clients SET FirstName=@FirstName,MiddleName=NULLIF(@MiddleName,N''),LastName=@LastName,
CompanyName=@CompanyName,ContactNumber=@ContactNumber,EmailAddress=@EmailAddress,Address=@Address,
LoyaltyPoints=CASE WHEN @CanUseActions=1 THEN @LoyaltyPoints ELSE LoyaltyPoints END,
TierId=CASE WHEN @CanUseActions=1 THEN @TierId ELSE TierId END
WHERE ClientId=@ClientId;";
            await using var command = new SqlCommand(sql, connection);
            AddClientParameters(command, request);
            command.Parameters.Add("@CanUseActions", SqlDbType.Bit).Value = canUseActions;
            command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
            if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new ClientApiErrorResponse { Error = "The client profile no longer exists." });
            return Ok(new ClientMutationResponse { ClientId = clientId });
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client profile could not be updated", detail: exception.Message);
        }
    }

    [HttpPut("{clientId:int}/archive")]
    public async Task<IActionResult> SetArchived(int clientId, [FromBody] ArchiveClientRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            await using var command = new SqlCommand("UPDATE dbo.Clients SET IsActive=@IsActive WHERE ClientId=@ClientId;", connection);
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = !request.Archived;
            command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
            if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new ClientApiErrorResponse { Error = "The client profile no longer exists." });
            return Ok(new ClientMutationResponse { ClientId = clientId });
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client profile could not be archived or restored", detail: exception.Message);
        }
    }

    [HttpGet("{clientId:int}/orders")]
    public async Task<IActionResult> GetOrderHistory(int clientId, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenTenantConnectionAsync(cancellationToken);
            var invoiceStatusFilter = await HasColumnAsync(connection, "PaymentTransactions", "InvoiceStatus", cancellationToken)
                ? "ISNULL(InvoiceStatus,N'') NOT IN (N'Voided',N'Refunded')"
                : "1=1";
            var sql = @"SELECT o.PrintOrderId,o.TicketNumber,o.ClientId,o.MaterialId,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,
ISNULL(m.MaterialName,N'') AS MaterialName,o.ProductCategory,o.WidthInches,o.HeightInches,o.Quantity,o.ArtworkNotes,o.Status,
o.Subtotal,o.DiscountAmount,o.TotalAmount,
CASE WHEN ISNULL(p.Paid,0)>=ISNULL(p.NetTotal,o.TotalAmount) THEN N'Paid' WHEN ISNULL(p.Paid,0)>0 THEN N'Partial' ELSE N'Unpaid' END AS PaymentStatus,
o.DueDate,o.CreatedAt
FROM dbo.PrintOrders AS o LEFT JOIN dbo.Clients AS c ON c.ClientId=o.ClientId LEFT JOIN dbo.Materials AS m ON m.MaterialId=o.MaterialId
OUTER APPLY (SELECT SUM(CASE WHEN " + invoiceStatusFilter + @" THEN AmountPaid ELSE 0 END) AS Paid,MAX(CASE WHEN " + invoiceStatusFilter + @" THEN NetTotal END) AS NetTotal FROM dbo.PaymentTransactions WHERE PrintOrderId=o.PrintOrderId) AS p
WHERE o.ClientId=@ClientId ORDER BY o.CreatedAt DESC;";
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@ClientId", SqlDbType.Int).Value = clientId;
            var orders = new List<ClientOrderRecord>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                orders.Add(new ClientOrderRecord
                {
                    PrintOrderId = reader.GetInt32(0), TicketNumber = Text(reader, 1), ClientId = reader.GetInt32(2), MaterialId = reader.GetInt32(3),
                    ClientName = Text(reader, 4), MaterialName = Text(reader, 5), ProductCategory = Text(reader, 6), WidthInches = reader.GetDecimal(7),
                    HeightInches = reader.GetDecimal(8), Quantity = reader.GetInt32(9), ArtworkNotes = Text(reader, 10), Status = Text(reader, 11),
                    Subtotal = reader.GetDecimal(12), DiscountAmount = reader.GetDecimal(13), TotalAmount = reader.GetDecimal(14), PaymentStatus = Text(reader, 15),
                    DueDate = NullableDate(reader, 16), CreatedAt = NullableDate(reader, 17)
                });
            return Ok(orders);
        }
        catch (Exception exception)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Client order history service operation failed", detail: exception.Message);
        }
    }

    private async Task<SqlConnection> OpenTenantConnectionAsync(CancellationToken cancellationToken)
    {
        var companyId = DatabaseBootstrapper.DefaultCompanyId;
        var header = Request.Headers["X-Company-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(header) && (!int.TryParse(header, out companyId) || companyId <= 0))
            throw new InvalidOperationException("X-Company-Id must be a positive integer.");
        var connectionString = DatabaseBootstrapper.ResolveTenantConnectionString(masterConnectionString, companyId);
        var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private async Task<bool> CanUseActionsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        var actor = await FrontDeskBranchScope.FromHeaderAsync(Request, connection, null, cancellationToken);
        return actor != null && await SubscriptionFeatureAccess.CanUseActionsAsync(connection, actor.BranchId, null, cancellationToken);
    }

    private static ClientValidationResponse Validate(ClientProfileRequest? request)
    {
        if (request == null) return Invalid("Please fill in all required fields before saving.");
        if (string.IsNullOrWhiteSpace(request.FirstName)) return Invalid("Please fill in all required fields before saving.", "FirstName");
        if (string.IsNullOrWhiteSpace(request.LastName)) return Invalid("Please fill in all required fields before saving.", "LastName");
        var clientType = string.IsNullOrWhiteSpace(request.ClientType)
            ? (string.IsNullOrWhiteSpace(request.CompanyName) ? "Individual" : "Business")
            : request.ClientType.Trim();
        if (!string.Equals(clientType, "Individual", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(clientType, "Business", StringComparison.OrdinalIgnoreCase))
            return Invalid("Choose Individual or Business for the account type.", "ClientType");
        if (string.Equals(clientType, "Business", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(request.CompanyName))
            return Invalid("Please enter a company name for a business account.", "CompanyName");
        if (string.IsNullOrWhiteSpace(request.ContactNumber)) return Invalid("Please fill in all required fields before saving.", "Phone");
        if (string.IsNullOrWhiteSpace(request.EmailAddress)) return Invalid("Please fill in all required fields before saving.", "Email");
        if (string.IsNullOrWhiteSpace(request.Address)) return Invalid("Please fill in all required fields before saving.", "Address");
        if (request.LoyaltyPoints < 0) return Invalid("Please enter a valid non-negative whole number of loyalty points.", "Points");
        if (!Regex.IsMatch(request.EmailAddress.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$")) return Invalid("Please enter a valid email address.", "Email");
        if (!Regex.IsMatch(request.ContactNumber.Trim(), @"^\+?\d{7,15}$")) return Invalid("Please enter a contact number containing 7 to 15 digits.", "Phone");
        return new ClientValidationResponse { IsValid = true };
    }

    private static ClientValidationResponse Invalid(string message, string? field = null) => new() { IsValid = false, Message = message, Field = field };

    private static async Task<bool> IsDuplicateAsync(SqlConnection connection, ClientProfileRequest request, int ignoredClientId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT TOP (1) 1 FROM dbo.Clients AS c WHERE c.ClientId<>@ClientId AND
(LTRIM(RTRIM(CONCAT(c.FirstName,N' ',c.LastName)))=@FullName OR
ISNULL(LTRIM(RTRIM(c.EmailAddress)),N'')=@EmailAddress OR ISNULL(LTRIM(RTRIM(c.ContactNumber)),N'')=@ContactNumber);";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ClientId", SqlDbType.Int).Value = ignoredClientId;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 250).Value = request.FirstName.Trim() + " " + request.LastName.Trim();
        command.Parameters.Add("@EmailAddress", SqlDbType.NVarChar, 150).Value = request.EmailAddress.Trim();
        command.Parameters.Add("@ContactNumber", SqlDbType.NVarChar, 50).Value = request.ContactNumber.Trim();
        return await command.ExecuteScalarAsync(cancellationToken) != null;
    }

    private static void AddClientParameters(SqlCommand command, ClientProfileRequest request)
    {
        command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 80).Value = request.FirstName.Trim();
        command.Parameters.Add("@MiddleName", SqlDbType.NVarChar, 80).Value = request.MiddleName?.Trim() ?? string.Empty;
        command.Parameters.Add("@LastName", SqlDbType.NVarChar, 80).Value = request.LastName.Trim();
        var individual = string.Equals(request.ClientType?.Trim(), "Individual", StringComparison.OrdinalIgnoreCase)
            || (string.IsNullOrWhiteSpace(request.ClientType) && string.IsNullOrWhiteSpace(request.CompanyName));
        command.Parameters.Add("@CompanyName", SqlDbType.NVarChar, 150).Value = individual ? string.Empty : (request.CompanyName ?? string.Empty).Trim();
        command.Parameters.Add("@ContactNumber", SqlDbType.NVarChar, 50).Value = request.ContactNumber.Trim();
        command.Parameters.Add("@EmailAddress", SqlDbType.NVarChar, 150).Value = request.EmailAddress.Trim();
        command.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = request.Address.Trim();
        command.Parameters.Add("@LoyaltyPoints", SqlDbType.Int).Value = request.LoyaltyPoints;
        command.Parameters.Add("@TierId", SqlDbType.Int).Value = request.TierId.HasValue && request.TierId.Value > 0 ? (object)request.TierId.Value : DBNull.Value;
    }

    private static async Task<bool> IsTierAvailableAsync(SqlConnection connection, int? tierId, CancellationToken cancellationToken)
    {
        if (!tierId.HasValue || tierId.Value == 0) return true;
        await using var command = new SqlCommand("SELECT COUNT(1) FROM dbo.ClientTiers WHERE TierId=@TierId AND IsActive=1", connection);
        command.Parameters.Add("@TierId", SqlDbType.Int).Value = tierId.Value;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 1;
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
}

public sealed class ClientMetricsResponse
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int NewThisMonth { get; set; }
}

public sealed class ClientDirectoryRecord
{
    public int ClientId { get; set; }
    public string ClientCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string EmailAddress { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int LoyaltyPoints { get; set; }
    public int TierId { get; set; }
    public string TierName { get; set; } = "Standard";
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string ClientType { get; set; } = string.Empty;
    public DateTime? LastOrder { get; set; }
    public int OrderCount { get; set; }
    public string ClientStatus { get; set; } = string.Empty;
}

public sealed class ClientOrderRecord
{
    public int PrintOrderId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int MaterialId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string ProductCategory { get; set; } = string.Empty;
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
}

public sealed class ClientProfileRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ClientType { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string EmailAddress { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int LoyaltyPoints { get; set; }
    public int? TierId { get; set; }
}

public sealed class ClientTierOption
{
    public int TierId { get; set; }
    public string TierName { get; set; } = string.Empty;
    public decimal DiscountRate { get; set; }
    public decimal PointsMultiplier { get; set; }
    public string EligibleServices { get; set; } = string.Empty;
}

public sealed class ClientValidationResponse
{
    public bool IsValid { get; set; }
    public bool Duplicate { get; set; }
    public string? Message { get; set; }
    public string? Field { get; set; }
}

public sealed class ClientMutationResponse
{
    public int ClientId { get; set; }
}

public sealed class ArchiveClientRequest
{
    public bool Archived { get; set; }
}

public sealed class ClientApiErrorResponse
{
    public string Error { get; set; } = string.Empty;
}
