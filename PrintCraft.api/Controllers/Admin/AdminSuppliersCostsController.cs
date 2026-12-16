using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/suppliers-costs")]
public sealed class AdminSuppliersCostsController : AdminControllerBase
{
    public AdminSuppliersCostsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetSuppliersCosts([FromQuery] int adminUserId, [FromQuery] string? tab, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            var sql = tab switch
            {
                "Supplier directory" => "SELECT s.SupplierId,s.SupplierName,s.Email ContactEmail,s.LeadTimeDays,s.Status,COUNT(m.MaterialId) MaterialCount FROM dbo.Suppliers s LEFT JOIN dbo.Materials m ON m.SupplierId=s.SupplierId GROUP BY s.SupplierId,s.SupplierName,s.Email,s.LeadTimeDays,s.Status ORDER BY s.SupplierName",
                "Cost history" => @"SELECT TOP(500) history.HistoryId,history.Material,history.Supplier,history.UnitCost,history.Quantity,history.EntryType,history.Details,history.Username ChangedBy,history.CreatedAt
FROM
(
    SELECT CONVERT(NVARCHAR(40),b.BatchId) HistoryId,m.MaterialName Material,COALESCE(NULLIF(b.SupplierReference,N''),N'Unassigned') Supplier,b.UnitCost,b.InitialQty Quantity,N'Batch Stock In' EntryType,CONCAT(N'Batch ',COALESCE(NULLIF(b.BatchCode,N''),CONVERT(NVARCHAR(20),b.BatchId)),N' · PHP ',CONVERT(NVARCHAR(30),b.UnitCost),N' per ',m.UnitOfMeasure) Details,b.CreatedBy Username,b.ReceivedDate CreatedAt
    FROM dbo.MaterialStockBatches b INNER JOIN dbo.Materials m ON m.MaterialId=b.MaterialId INNER JOIN dbo.Branches br ON br.BranchId=b.BranchId
    UNION ALL
    SELECT CONVERT(NVARCHAR(40),a.LogId),m.MaterialName,COALESCE(NULLIF(SUBSTRING(a.Details,CHARINDEX(N'; Supplier=',a.Details)+11,CHARINDEX(N'; Previous PHP',a.Details)-CHARINDEX(N'; Supplier=',a.Details)-11),N''),s.SupplierName,N'Unassigned'),
    COALESCE(TRY_CONVERT(DECIMAL(18,4),SUBSTRING(a.Details,CHARINDEX(N'; New PHP ',a.Details)+10,CHARINDEX(N'; Effective ',a.Details)-CHARINDEX(N'; New PHP ',a.Details)-10)),m.UnitCost),CAST(NULL AS DECIMAL(18,3)),N'Baseline cost',a.Details,a.Username,a.CreatedAt
    FROM dbo.AuditLogs a CROSS APPLY(SELECT CHARINDEX(N'MaterialId=',a.Details)+11 StartAt) marker CROSS APPLY(SELECT CHARINDEX(N';',a.Details+N';',marker.StartAt)-marker.StartAt ValueLength) parsedLength CROSS APPLY(SELECT TRY_CONVERT(INT,SUBSTRING(a.Details,marker.StartAt,parsedLength.ValueLength)) MaterialId) parsed INNER JOIN dbo.Materials m ON m.MaterialId=parsed.MaterialId LEFT JOIN dbo.Suppliers s ON s.SupplierId=m.SupplierId
    WHERE a.Module=N'Suppliers & Costs' AND a.Action=N'Cost History'
) history ORDER BY history.CreatedAt DESC",
                _ => @"SELECT m.MaterialId,m.MaterialName,m.Category,m.UnitOfMeasure,m.UnitCost,m.QuantityOnHand,m.ReorderLevel,m.LastUpdatedAt,s.SupplierId,s.SupplierName,s.Email ContactEmail,s.LeadTimeDays,s.Status SupplierStatus,
CASE WHEN previous.PreviousCost IS NULL OR previous.PreviousCost=0 OR previous.PreviousCost=m.UnitCost THEN N'Stable'
WHEN m.UnitCost>previous.PreviousCost THEN CONCAT(N'+',CONVERT(NVARCHAR(20),CONVERT(DECIMAL(8,1),(m.UnitCost-previous.PreviousCost)*100/previous.PreviousCost)),N'%')
ELSE CONCAT(CONVERT(NVARCHAR(20),CONVERT(DECIMAL(8,1),(m.UnitCost-previous.PreviousCost)*100/previous.PreviousCost)),N'%') END CostChange,
CASE WHEN m.IsActive=1 AND s.Status=N'Active' THEN N'Active' ELSE N'Archived' END Status
FROM dbo.Materials m LEFT JOIN dbo.Suppliers s ON s.SupplierId=m.SupplierId
OUTER APPLY(SELECT TOP(1) TRY_CONVERT(DECIMAL(18,2),SUBSTRING(a.Details,CHARINDEX(N'Previous PHP ',a.Details)+13,CHARINDEX(N'; New PHP',a.Details)-CHARINDEX(N'Previous PHP ',a.Details)-13)) PreviousCost FROM dbo.AuditLogs a WHERE a.Module=N'Suppliers & Costs' AND a.Action=N'Cost History' AND a.Details LIKE N'MaterialId='+CONVERT(NVARCHAR(20),m.MaterialId)+N';%' AND CHARINDEX(N'Previous PHP ',a.Details)>0 AND CHARINDEX(N'; New PHP',a.Details)>CHARINDEX(N'Previous PHP ',a.Details) ORDER BY a.CreatedAt DESC,a.LogId DESC) previous
ORDER BY s.SupplierName,m.MaterialName"
            };
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Suppliers and material costs could not be loaded"); }
    }

    [HttpPut]
    public async Task<IActionResult> SaveSupplierOrMaterialCost([FromBody] AdminModuleSaveRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest(new { error = "Supplier or material cost details are required." });
        try
        {
            await using var actor = await OpenAdminContextAsync(request.AdminUserId, cancellationToken);
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            int affected;
            if (request.Tab == "Supplier directory")
            {
                var name = Text(request, "SupplierName");
                var email = Text(request, "ContactEmail");
                var lead = Integer(request, "LeadTimeDays");
                if (string.IsNullOrWhiteSpace(name) || name.Length > 120 || email.Length > 100 || lead < 0 || lead > 3650)
                    return BadRequest(new { error = "Enter a supplier name, valid contact email, and lead time between 0 and 3650 days." });
                if (request.Id == 0)
                {
                    if (NullableInteger(request, "MaterialId") is not int materialId || string.IsNullOrWhiteSpace(Text(request, "UnitOfMeasure")) || Text(request, "UnitOfMeasure").Length > 30 || Number(request, "UnitCost") < 0)
                        return BadRequest(new { error = "A material, unit of measure, and non-negative baseline unit cost are required." });
                    await using var material = new SqlCommand("SELECT MaterialName,UnitCost FROM dbo.Materials WITH (UPDLOCK,HOLDLOCK) WHERE MaterialId=@Id AND IsActive=1", actor.Connection, transaction);
                    material.Parameters.AddWithValue("@Id", materialId);
                    await using var materialReader = await material.ExecuteReaderAsync(cancellationToken);
                    if (!await materialReader.ReadAsync(cancellationToken)) return BadRequest(new { error = "Select an active material for the baseline cost." });
                    var materialName = materialReader.GetString(0);
                    var oldCost = materialReader.GetDecimal(1);
                    await materialReader.CloseAsync();
                    int supplierId;
                    await using (var createSupplier = new SqlCommand("INSERT dbo.Suppliers(SupplierName,Email,LeadTimeDays,Status) VALUES(@Name,@Email,@Lead,N'Active'); SELECT CONVERT(int,SCOPE_IDENTITY());", actor.Connection, transaction))
                    {
                        createSupplier.Parameters.AddWithValue("@Name", name.Trim());
                        createSupplier.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(email) ? DBNull.Value : email.Trim());
                        createSupplier.Parameters.AddWithValue("@Lead", lead);
                        supplierId = Convert.ToInt32(await createSupplier.ExecuteScalarAsync(cancellationToken));
                    }
                    var unit = Text(request, "UnitOfMeasure").Trim();
                    var newCost = Number(request, "UnitCost");
                    affected = await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.Materials SET SupplierId=@SupplierId,UnitOfMeasure=@Unit,Unit=LEFT(@Unit,20),UnitCost=@Cost,LastUpdatedAt=@Date WHERE MaterialId=@MaterialId AND IsActive=1", cancellationToken,
                        ("@SupplierId", supplierId), ("@Unit", unit), ("@Cost", newCost), ("@Date", Date(request, "LastUpdatedAt")), ("@MaterialId", materialId));
                    if (affected != 1) return NotFound(new { error = "The selected material no longer exists." });
                    var details = "MaterialId=" + materialId + "; Material=" + materialName + "; Supplier=" + name.Trim() + "; Previous PHP " + oldCost.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "; New PHP " + newCost.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "; Effective " + Date(request, "LastUpdatedAt").ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    await AuditLogger.LogAsync(actor.Connection, transaction, actor.UserId, null, "Admin", actor.Username, "Suppliers & Costs", "Cost History", details, cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return Ok(new { saved = true, supplierId });
                }
                var sql = "UPDATE dbo.Suppliers SET SupplierName=@Name,Email=@Email,LeadTimeDays=@Lead,Status=@Status WHERE SupplierId=@Id";
                affected = await ExecuteAsync(actor.Connection, transaction, sql, cancellationToken,
                    ("@Name", name.Trim()), ("@Email", string.IsNullOrWhiteSpace(email) ? null : email.Trim()), ("@Lead", lead), ("@Status", Text(request, "Status")), ("@Id", request.Id));
                if (affected != 1) return NotFound(new { error = "The selected supplier no longer exists." });
                await AuditAsync(actor.Connection, transaction, actor, "Suppliers & Costs", request.Id == 0 ? "Supplier created" : "Supplier updated", cancellationToken);
            }
            else
            {
                if (request.Id <= 0) return BadRequest(new { error = "Select a material before updating its supplier cost." });
                var materialId = request.Id;
                await using var oldMaterial = new SqlCommand("SELECT m.MaterialName,m.UnitCost,COALESCE(s.SupplierName,N'Unassigned') FROM dbo.Materials m WITH (UPDLOCK,HOLDLOCK) LEFT JOIN dbo.Suppliers s ON s.SupplierId=m.SupplierId WHERE m.MaterialId=@Id", actor.Connection, transaction);
                oldMaterial.Parameters.Add("@Id", SqlDbType.Int).Value = materialId;
                string materialName;
                decimal oldCost;
                string oldSupplier;
                await using (var reader = await oldMaterial.ExecuteReaderAsync(cancellationToken))
                {
                    if (!await reader.ReadAsync(cancellationToken)) return NotFound(new { error = "The selected material no longer exists." });
                    materialName = reader.GetString(0);
                    oldCost = reader.GetDecimal(1);
                    oldSupplier = reader.GetString(2);
                }
                var newCost = Number(request, "UnitCost");
                var unit = Text(request, "UnitOfMeasure").Trim();
                if (newCost < 0 || string.IsNullOrWhiteSpace(unit) || unit.Length > 30)
                    return BadRequest(new { error = "Enter a non-negative unit cost and a valid unit of measure." });
                var supplierId = NullableInteger(request, "SupplierId");
                if (!supplierId.HasValue)
                {
                    var supplierName = Text(request, "SupplierName").Trim();
                    var email = Text(request, "ContactEmail").Trim();
                    if (string.IsNullOrWhiteSpace(supplierName) || supplierName.Length > 120 || email.Length > 100)
                        return BadRequest(new { error = "Choose an active supplier or enter valid supplier details." });
                    await using var createSupplier = new SqlCommand("INSERT dbo.Suppliers(SupplierName,Email,LeadTimeDays,Status) VALUES(@Name,@Email,0,N'Active'); SELECT CONVERT(int,SCOPE_IDENTITY());", actor.Connection, transaction);
                    createSupplier.Parameters.AddWithValue("@Name", supplierName);
                    createSupplier.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(email) ? DBNull.Value : email);
                    supplierId = Convert.ToInt32(await createSupplier.ExecuteScalarAsync(cancellationToken));
                }
                const string sql = "UPDATE dbo.Materials SET SupplierId=@SupplierId,UnitOfMeasure=@Unit,Unit=LEFT(@Unit,20),UnitCost=@Cost,LastUpdatedAt=@Date WHERE MaterialId=@Id";
                affected = await ExecuteAsync(actor.Connection, transaction, sql, cancellationToken,
                    ("@SupplierId", supplierId), ("@Unit", unit), ("@Cost", newCost), ("@Date", Date(request, "LastUpdatedAt")), ("@Id", request.Id));
                if (affected != 1) return NotFound(new { error = "The selected material no longer exists." });
                await using var supplierNameCommand = new SqlCommand("SELECT SupplierName FROM dbo.Suppliers WHERE SupplierId=@Id", actor.Connection, transaction);
                supplierNameCommand.Parameters.Add("@Id", SqlDbType.Int).Value = supplierId.Value;
                var supplierNameForHistory = Convert.ToString(await supplierNameCommand.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
                var detail = "MaterialId=" + materialId + "; Material=" + materialName + "; Supplier=" + supplierNameForHistory + "; Previous PHP " + oldCost.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "; New PHP " + newCost.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "; Effective " + Date(request, "LastUpdatedAt").ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + "; Previous supplier=" + oldSupplier;
                await AuditLogger.LogAsync(actor.Connection, transaction, actor.UserId, null, "Admin", actor.Username, "Suppliers & Costs", "Cost History", detail, cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Supplier or material cost could not be saved"); }
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> ArchiveSupplierOrMaterial(int id, [FromQuery] int adminUserId, [FromQuery] string? tab, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (id <= 0) return BadRequest(new { error = "A valid supplier or material ID is required." });
            var isSupplier = tab == "Supplier directory";
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var sql = isSupplier
                ? "UPDATE dbo.Suppliers SET Status=N'Archived' WHERE SupplierId=@Id"
                : "UPDATE dbo.Materials SET IsActive=0 WHERE MaterialId=@Id";
            var affected = await ExecuteAsync(actor.Connection, transaction, sql, cancellationToken, ("@Id", id));
            if (affected != 1) return NotFound(new { error = "The selected supplier or material no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Suppliers & Costs", isSupplier ? "Supplier archived" : "Material archived", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { archived = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Supplier or material could not be archived"); }
    }
}
