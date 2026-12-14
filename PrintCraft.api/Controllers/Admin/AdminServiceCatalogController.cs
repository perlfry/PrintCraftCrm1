using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/services")]
public sealed class AdminServiceCatalogController : AdminControllerBase
{
    public AdminServiceCatalogController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetServices([FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            const string sql = "SELECT sc.ServiceId,sc.ServiceName,sc.Category,sc.UnitType,sc.BasePrice,sc.MaterialCost,CASE WHEN sc.BasePrice<=0 THEN 0 ELSE CAST(100.0*(sc.BasePrice-sc.MaterialCost)/sc.BasePrice AS DECIMAL(5,1)) END MarginPercent,sc.IsActive,CASE WHEN sc.IsActive=1 THEN N'Active' ELSE N'Archived' END Status FROM dbo.ServiceCatalog sc ORDER BY sc.Category,sc.ServiceName";
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Service catalog could not be loaded"); }
    }

    [HttpPut]
    public async Task<IActionResult> SaveService([FromBody] AdminModuleSaveRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest(new { error = "Service details are required." });
        var name = Text(request, "ServiceName");
        var category = Text(request, "Category");
        var unit = Text(request, "UnitType");
        var price = Number(request, "BasePrice");
        var materialCost = Number(request, "MaterialCost");
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || string.IsNullOrWhiteSpace(category) || category.Length > 60 || string.IsNullOrWhiteSpace(unit) || unit.Length > 30 || price <= 0m || materialCost < 0m)
            return BadRequest(new { error = "Enter a service name, category, unit type, positive selling price, and non-negative material cost within the allowed field lengths." });
        try
        {
            await using var actor = await OpenAdminContextAsync(request.AdminUserId, cancellationToken);
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            const string sql = "INSERT dbo.ServiceCatalog(ServiceName,Category,UnitType,BasePrice,MaterialCost,IsActive) VALUES(@Name,@Category,@Unit,@Price,@Cost,@Active)";
            const string update = "UPDATE dbo.ServiceCatalog SET ServiceName=@Name,Category=@Category,UnitType=@Unit,BasePrice=@Price,MaterialCost=@Cost,IsActive=@Active WHERE ServiceId=@Id";
            var affected = await ExecuteAsync(actor.Connection, transaction, request.Id == 0 ? sql : update, cancellationToken,
                ("@Name", name), ("@Category", category), ("@Unit", unit), ("@Price", price), ("@Cost", materialCost), ("@Active", Bool(request, "IsActive")), ("@Id", request.Id));
            if (affected != 1) return NotFound(new { error = "The selected service no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Service Catalog", request.Id == 0 ? "Service created" : "Service updated", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Service could not be saved"); }
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> ArchiveService(int id, [FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (id <= 0) return BadRequest(new { error = "A valid service ID is required." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var affected = await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.ServiceCatalog SET IsActive=0 WHERE ServiceId=@Id", cancellationToken, ("@Id", id));
            if (affected != 1) return NotFound(new { error = "The selected service no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Service Catalog", "Service archived", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { archived = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Service could not be archived"); }
    }
}
