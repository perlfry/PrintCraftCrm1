using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/stock")]
public sealed class BranchManagerStockController : BranchManagerControllerBase
{
    public BranchManagerStockController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetStock([FromQuery] string? search, [FromQuery] string? category, [FromQuery] bool includeArchived, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT MaterialId,MaterialCode,MaterialName,Category,Unit,UnitOfMeasure,ISNULL(CurrentStock,QuantityOnHand) AS CurrentStock,QuantityOnHand,ReorderLevel,UnitCost,ISNULL(IsArchived,0),
CASE WHEN ISNULL(CurrentStock,QuantityOnHand)<=0 THEN N'Critical' WHEN ISNULL(CurrentStock,QuantityOnHand)<=ReorderLevel THEN N'Low Stock' ELSE N'In Stock' END AS StockStatus
FROM dbo.Materials WHERE BranchId=@BranchId AND ((IsActive=1 AND ISNULL(IsArchived,0)=0) OR (@IncludeArchived=1 AND ISNULL(IsArchived,0)=1)) AND (@Search=N'' OR MaterialName LIKE @Like OR MaterialCode LIKE @Like OR Category LIKE @Like) AND (@Category=N'' OR Category=@Category)
ORDER BY CASE WHEN ISNULL(CurrentStock,QuantityOnHand)<=0 THEN 0 WHEN ISNULL(CurrentStock,QuantityOnHand)<=ReorderLevel THEN 1 ELSE 2 END,MaterialName;";
            await using var command = new SqlCommand(sql, manager.Connection); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); var term = search?.Trim() ?? string.Empty; Add(command, "@Search", SqlDbType.NVarChar, term, 200); Add(command, "@Like", SqlDbType.NVarChar, term.Length == 0 ? string.Empty : "%" + term + "%", 202); Add(command, "@Category", SqlDbType.NVarChar, category?.Trim() ?? string.Empty, 80); Add(command, "@IncludeArchived", SqlDbType.Bit, includeArchived);
            var rows = await ReadListAsync(command, reader => new BranchMaterialRecord { MaterialId = Integer(reader, 0), MaterialCode = Text(reader, 1), MaterialName = Text(reader, 2), Category = Text(reader, 3), Unit = Text(reader, 4), UnitOfMeasure = Text(reader, 5), CurrentStock = Decimal(reader, 6), QuantityOnHand = Decimal(reader, 7), ReorderLevel = Decimal(reader, 8), UnitCost = Decimal(reader, 9), IsArchived = reader.GetBoolean(10), StockStatus = Text(reader, 11) }, cancellationToken);
            return Ok(rows);
        }
        catch (Exception exception) { return ServiceError(exception, "Branch materials could not be loaded"); }
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT DISTINCT Category FROM dbo.Materials WHERE BranchId=@BranchId AND IsActive=1 AND ISNULL(IsArchived,0)=0 ORDER BY Category;", manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            return Ok(await ReadListAsync(command, reader => Text(reader, 0), cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Material categories could not be loaded"); }
    }

    [HttpGet("{materialId:int}/details")]
    public async Task<IActionResult> GetMaterialDetails(int materialId, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            BranchMaterialRecord? material;
            await using (var command = new SqlCommand(@"SELECT MaterialId,MaterialCode,MaterialName,Category,Unit,UnitOfMeasure,ISNULL(CurrentStock,QuantityOnHand),QuantityOnHand,ReorderLevel,UnitCost,ISNULL(IsArchived,0),
CASE WHEN ISNULL(CurrentStock,QuantityOnHand)<=0 THEN N'Critical' WHEN ISNULL(CurrentStock,QuantityOnHand)<=ReorderLevel THEN N'Low Stock' ELSE N'In Stock' END
FROM dbo.Materials WHERE MaterialId=@MaterialId AND BranchId=@BranchId;", manager.Connection))
            {
                Add(command, "@MaterialId", SqlDbType.Int, materialId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                var rows = await ReadListAsync(command, reader => new BranchMaterialRecord { MaterialId = Integer(reader, 0), MaterialCode = Text(reader, 1), MaterialName = Text(reader, 2), Category = Text(reader, 3), Unit = Text(reader, 4), UnitOfMeasure = Text(reader, 5), CurrentStock = Decimal(reader, 6), QuantityOnHand = Decimal(reader, 7), ReorderLevel = Decimal(reader, 8), UnitCost = Decimal(reader, 9), IsArchived = reader.GetBoolean(10), StockStatus = Text(reader, 11) }, cancellationToken);
                material = rows.Count == 0 ? null : rows[0];
            }
            if (material == null) return NotFound(new { error = "The selected material is not assigned to this branch." });
            var batches = new List<BranchMaterialBatchRecord>();
            await using (var command = new SqlCommand("SELECT BatchId,BatchCode,SupplierReference,ReceivedDate,ExpiryDate,InitialQty,RemainingQty,UnitCost FROM dbo.MaterialStockBatches WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND RemainingQty>0 AND (ExpiryDate IS NULL OR ExpiryDate>=CONVERT(date,GETDATE())) ORDER BY CASE WHEN ExpiryDate IS NULL THEN 1 ELSE 0 END,ExpiryDate,ReceivedDate,BatchId;", manager.Connection))
            {
                Add(command, "@MaterialId", SqlDbType.Int, materialId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                batches = await ReadListAsync(command, reader => new BranchMaterialBatchRecord { BatchId = Integer(reader, 0), BatchCode = Text(reader, 1), SupplierReference = Text(reader, 2), ReceivedDate = reader.GetDateTime(3), ExpiryDate = NullableDate(reader, 4), InitialQty = Decimal(reader, 5), RemainingQty = Decimal(reader, 6), UnitCost = Decimal(reader, 7) }, cancellationToken);
            }
            var movements = new List<BranchStockHistoryRecord>();
            await using (var command = new SqlCommand("SELECT TOP (100) mm.MaterialMovementId,mm.CreatedBy,CONCAT(mm.MovementType,N' · ',CONVERT(NVARCHAR(40),mm.Quantity),N' · ',COALESCE(NULLIF(mm.ReferenceCode,N''),N'No reference'),N' · ',COALESCE(mm.Notes,N'')) AS Details,mm.CreatedAt FROM dbo.MaterialMovements mm WHERE mm.MaterialId=@MaterialId AND mm.BranchId=@BranchId ORDER BY mm.CreatedAt DESC,mm.MaterialMovementId DESC;", manager.Connection))
            {
                Add(command, "@MaterialId", SqlDbType.Int, materialId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                movements = await ReadListAsync(command, reader => new BranchStockHistoryRecord { LogId = Integer(reader, 0), Username = Text(reader, 1), Details = Text(reader, 2), CreatedAt = reader.GetDateTime(3) }, cancellationToken);
            }
            return Ok(new BranchMaterialDetailsRecord { Material = material, Batches = batches, Movements = movements });
        }
        catch (Exception exception) { return ServiceError(exception, "Material details could not be loaded"); }
    }

    [HttpGet("batches")]
    public async Task<IActionResult> GetActiveBatches([FromQuery] int? materialId, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT b.MaterialId,m.MaterialName,b.BatchId,b.BatchCode,b.SupplierReference,b.ReceivedDate,b.ExpiryDate,b.InitialQty,b.RemainingQty,b.UnitCost
FROM dbo.MaterialStockBatches b
INNER JOIN dbo.Materials m ON m.MaterialId=b.MaterialId AND m.BranchId=b.BranchId
WHERE b.BranchId=@BranchId AND b.RemainingQty>0 AND (b.ExpiryDate IS NULL OR b.ExpiryDate>=CONVERT(date,GETDATE())) AND (@MaterialId IS NULL OR b.MaterialId=@MaterialId)
ORDER BY b.MaterialId,CASE WHEN b.ExpiryDate IS NULL THEN 1 ELSE 0 END,b.ExpiryDate,b.ReceivedDate,b.BatchId;";
            await using var command = new SqlCommand(sql, manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            Add(command, "@MaterialId", SqlDbType.Int, materialId);
            return Ok(await ReadListAsync(command, reader => new BranchMaterialBatchRecord
            {
                MaterialId = Integer(reader, 0),
                MaterialName = Text(reader, 1),
                BatchId = Integer(reader, 2),
                BatchCode = Text(reader, 3),
                SupplierReference = Text(reader, 4),
                ReceivedDate = reader.GetDateTime(5),
                ExpiryDate = NullableDate(reader, 6),
                InitialQty = Decimal(reader, 7),
                RemainingQty = Decimal(reader, 8),
                UnitCost = Decimal(reader, 9)
            }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Active material batches could not be loaded"); }
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int? materialId, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT TOP (100) MaterialMovementId,CreatedBy,CONCAT(MovementType,N' · ',CONVERT(NVARCHAR(40),Quantity),N' · ',COALESCE(NULLIF(ReferenceCode,N''),N'No reference'),N' · ',COALESCE(Notes,N'')),CreatedAt FROM dbo.MaterialMovements WHERE BranchId=@BranchId AND (@MaterialId IS NULL OR MaterialId=@MaterialId) ORDER BY CreatedAt DESC,MaterialMovementId DESC;", manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            Add(command, "@MaterialId", SqlDbType.Int, materialId);
            return Ok(await ReadListAsync(command, reader => new BranchStockHistoryRecord { LogId = Integer(reader, 0), Username = Text(reader, 1), Details = Text(reader, 2), CreatedAt = reader.GetDateTime(3) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branch stock history could not be loaded"); }
    }

    [HttpGet("suppliers")]
    public async Task<IActionResult> GetSuppliers(CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT SupplierId,SupplierName FROM dbo.Suppliers WHERE Status=N'Active' ORDER BY SupplierName;", manager.Connection);
            return Ok(await ReadListAsync(command, reader => new BranchSupplierRecord { SupplierId = Integer(reader, 0), SupplierName = Text(reader, 1) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branch material suppliers could not be loaded"); }
    }

    [HttpPost]
    public async Task<IActionResult> AddMaterial([FromBody] AddBranchMaterialRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.MaterialCode) || string.IsNullOrWhiteSpace(request.MaterialName) || string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.Unit)) return BadRequest(new { error = "Material code, name, category, and unit are required." });
            if (request.MaterialCode.Trim().Length > 50 || request.MaterialName.Trim().Length > 120 || request.Category.Trim().Length > 80 || request.Unit.Trim().Length > 20) return BadRequest(new { error = "Material code, name, category, or unit exceeds its database field length." });
            if (request.OpeningQuantity < 0 || request.ReorderLevel < 0 || request.UnitCost < 0) return BadRequest(new { error = "Opening stock, reorder level, and unit cost cannot be negative." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (request.SupplierId.HasValue)
            {
                await using var supplier = new SqlCommand("SELECT COUNT(1) FROM dbo.Suppliers WHERE SupplierId=@SupplierId AND Status=N'Active';", manager.Connection, transaction); Add(supplier, "@SupplierId", SqlDbType.Int, request.SupplierId.Value);
                if (Convert.ToInt32(await supplier.ExecuteScalarAsync(cancellationToken)) != 1) return BadRequest(new { error = "The selected supplier is not active." });
            }
            int materialId;
            const string sql = @"INSERT dbo.Materials(MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,IsActive,LastUpdatedAt,BranchId,CurrentStock,Unit,SupplierId,IsArchived)
VALUES(@Code,@Name,@Category,@Unit,@Cost,0,@Reorder,1,SYSUTCDATETIME(),@BranchId,0,@Unit,@SupplierId,0);
SELECT CONVERT(int,SCOPE_IDENTITY());";
            await using (var command = new SqlCommand(sql, manager.Connection, transaction))
            {
                Add(command, "@Code", SqlDbType.NVarChar, request.MaterialCode.Trim(), 50); Add(command, "@Name", SqlDbType.NVarChar, request.MaterialName.Trim(), 120); Add(command, "@Category", SqlDbType.NVarChar, request.Category.Trim(), 80); Add(command, "@Unit", SqlDbType.NVarChar, request.Unit.Trim(), 30); Add(command, "@Cost", SqlDbType.Decimal, request.UnitCost); Add(command, "@Reorder", SqlDbType.Decimal, request.ReorderLevel); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@SupplierId", SqlDbType.Int, request.SupplierId); materialId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
            }
            if (request.OpeningQuantity > 0)
                await MaterialStockLedger.ReceiveAsync(manager.Connection, transaction, manager.BranchId, materialId, request.OpeningQuantity, request.UnitCost, "OPENING", null, null, manager.Username, "OPENING", "Opening stock", cancellationToken);
            AddCommonAudit(manager.Connection, transaction, manager, "Material Stock", "Material Added", "BranchId=" + manager.BranchId + "; Material=" + request.MaterialName.Trim() + "; SKU=" + request.MaterialCode.Trim());
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Branch material could not be added"); }
    }

    [HttpPost("{materialId:int}/adjust")]
    public async Task<IActionResult> AdjustStock(int materialId, [FromBody] StockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || (request.Movement != "Stock received" && request.Movement != "Waste / Spoilage")) return BadRequest(new { error = "Choose a supported stock movement." });
            if (request.Quantity <= 0) return BadRequest(new { error = "Adjustment quantity must be greater than zero." });
            if (string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { error = "A stock adjustment reason is required." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (request.Movement == "Stock received")
            {
                decimal unitCost;
                await using (var cost = new SqlCommand("SELECT UnitCost FROM dbo.Materials WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1;", manager.Connection, transaction))
                {
                    Add(cost, "@MaterialId", SqlDbType.Int, materialId); Add(cost, "@BranchId", SqlDbType.Int, manager.BranchId);
                    var value = await cost.ExecuteScalarAsync(cancellationToken);
                    if (value == null || value == DBNull.Value) return NotFound(new { error = "The material is not assigned to this branch." });
                    unitCost = Convert.ToDecimal(value);
                }
                await MaterialStockLedger.ReceiveAsync(manager.Connection, transaction, manager.BranchId, materialId, request.Quantity, unitCost, null, request.Reference, null, manager.Username, request.Reference, request.Reason.Trim(), cancellationToken);
            }
            else
            {
                await MaterialStockLedger.ConsumeFifoAsync(manager.Connection, transaction, manager.BranchId, materialId, request.Quantity, request.Movement, request.Reference, request.Reason.Trim(), manager.Username, cancellationToken);
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Material Stock", "Stock Adjustment", "MaterialId=" + materialId + "; Movement=" + request.Movement + "; Quantity=" + request.Quantity.ToString(CultureInfo.InvariantCulture) + "; Reason=" + request.Reason.Trim());
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (InvalidOperationException exception) { return Conflict(new { error = exception.Message }); }
        catch (Exception exception) { return ServiceError(exception, "Stock adjustment could not be recorded"); }
    }

    [HttpPost("batch-in")]
    public Task<IActionResult> BatchStockIn([FromBody] StockBatchMovementRequest request, CancellationToken cancellationToken) => ApplyBatchMovementAsync(request, true, cancellationToken);

    [HttpPost("batch-out")]
    public Task<IActionResult> BatchStockOut([FromBody] StockBatchMovementRequest request, CancellationToken cancellationToken) => ApplyBatchMovementAsync(request, false, cancellationToken);

    private async Task<IActionResult> ApplyBatchMovementAsync(StockBatchMovementRequest request, bool stockIn, CancellationToken cancellationToken)
    {
        if (request?.Lines == null || request.Lines.Count == 0) return BadRequest(new { error = "Add at least one material line." });
        if (request.Lines.Any(line => line.MaterialId <= 0 || line.Quantity <= 0 || (stockIn && line.UnitCost < 0))) return BadRequest(new { error = "Each line requires a material and positive quantity; unit cost cannot be negative." });
        if (request.Reference?.Trim().Length > 100 || request.Notes?.Trim().Length > 450) return BadRequest(new { error = "The batch reference or notes exceed the allowed length." });
        if (!stockIn && request.Reason != "Damaged / Spoiled" && request.Reason != "Internal Sample" && request.Reason != "Manual Adjustment") return BadRequest(new { error = "Choose a supported stock-out reason." });
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            string supplierName = string.Empty;
            if (stockIn && request.SupplierId.HasValue)
            {
                await using var supplier = new SqlCommand("SELECT SupplierName FROM dbo.Suppliers WHERE SupplierId=@SupplierId AND Status=N'Active';", manager.Connection, transaction);
                Add(supplier, "@SupplierId", SqlDbType.Int, request.SupplierId.Value);
                var supplierValue = await supplier.ExecuteScalarAsync(cancellationToken);
                if (supplierValue == null || supplierValue == DBNull.Value) return BadRequest(new { error = "The selected supplier is not active." });
                supplierName = Convert.ToString(supplierValue, CultureInfo.InvariantCulture) ?? string.Empty;
            }
            foreach (var line in request.Lines)
            {
                if (stockIn)
                    await MaterialStockLedger.ReceiveAsync(manager.Connection, transaction, manager.BranchId, line.MaterialId, line.Quantity, line.UnitCost, line.BatchCode, supplierName, line.ExpiryDate, manager.Username, request.Reference, request.Notes?.Trim() ?? string.Empty, cancellationToken);
                else
                    await MaterialStockLedger.ConsumeFifoAsync(manager.Connection, transaction, manager.BranchId, line.MaterialId, line.Quantity, "Stock Out", request.Reference, BuildStockOutNotes(request), manager.Username, cancellationToken);
            }
            var auditDetails = "Lines=" + request.Lines.Count + "; Reference=" + (request.Reference?.Trim() ?? string.Empty) + "; " + (stockIn ? "Supplier=" + supplierName : "Reason=" + request.Reason.Trim());
            if (!string.IsNullOrWhiteSpace(request.Notes)) auditDetails += "; Notes=" + request.Notes.Trim();
            AddCommonAudit(manager.Connection, transaction, manager, "Material Stock", stockIn ? "Batch Stock In" : "Batch Stock Out", auditDetails);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, affectedCount = request.Lines.Count });
        }
        catch (InvalidOperationException exception) { return Conflict(new { error = exception.Message }); }
        catch (Exception exception) { return ServiceError(exception, stockIn ? "Batch stock-in could not be recorded" : "Batch stock-out could not be recorded"); }
    }

    private static string BuildStockOutNotes(StockBatchMovementRequest request)
    {
        var notes = request.Reason.Trim();
        return string.IsNullOrWhiteSpace(request.Notes) ? notes : notes + "; " + request.Notes.Trim();
    }

    [HttpPost("{materialId:int}/archive")]
    public async Task<IActionResult> ArchiveMaterial(int materialId, [FromBody] ArchiveMaterialRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await using var update = new SqlCommand("UPDATE dbo.Materials SET IsArchived=@Archived,IsActive=@Active,LastUpdatedAt=SYSUTCDATETIME() WHERE MaterialId=@MaterialId AND BranchId=@BranchId;", manager.Connection, transaction);
            Add(update, "@Archived", SqlDbType.Bit, request?.Archived ?? true); Add(update, "@Active", SqlDbType.Bit, !(request?.Archived ?? true)); Add(update, "@MaterialId", SqlDbType.Int, materialId); Add(update, "@BranchId", SqlDbType.Int, manager.BranchId);
            if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new { error = "The material is not assigned to this branch." });
            AddCommonAudit(manager.Connection, transaction, manager, "Material Stock", request?.Archived == false ? "Material Restored" : "Material Archived", "MaterialId=" + materialId);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, archived = request?.Archived ?? true });
        }
        catch (Exception exception) { return ServiceError(exception, "Material archive state could not be changed"); }
    }

    [HttpPost("{materialId:int}/restock")]
    public async Task<IActionResult> RequestRestock(int materialId, [FromBody] RestockRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || request.Quantity <= 0 || string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { error = "A positive restock quantity and reason are required." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = "SELECT b.BranchName,m.MaterialName,m.Unit FROM dbo.Materials m INNER JOIN dbo.Branches b ON b.BranchId=m.BranchId WHERE m.MaterialId=@MaterialId AND m.BranchId=@BranchId;";
            string details;
            await using (var command = new SqlCommand(sql, manager.Connection))
            {
                Add(command, "@MaterialId", SqlDbType.Int, materialId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return NotFound(new { error = "The selected material is not assigned to this branch." });
                details = "Branch " + Text(reader, 0) + ": " + Text(reader, 1) + "; quantity " + request.Quantity.ToString(CultureInfo.InvariantCulture) + " " + Text(reader, 2) + "; reason: " + request.Reason.Trim();
            }
            AddCommonAudit(manager.Connection, null, manager, "Stock", "Restock request", details);
            return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Restock request could not be recorded"); }
    }
}

public sealed class BranchMaterialRecord { public int MaterialId { get; set; } public string MaterialCode { get; set; } = string.Empty; public string MaterialName { get; set; } = string.Empty; public string Category { get; set; } = string.Empty; public string Unit { get; set; } = string.Empty; public string UnitOfMeasure { get; set; } = string.Empty; public decimal CurrentStock { get; set; } public decimal QuantityOnHand { get; set; } public decimal ReorderLevel { get; set; } public decimal UnitCost { get; set; } public bool IsArchived { get; set; } public string StockStatus { get; set; } = string.Empty; }
public sealed class BranchMaterialBatchRecord { public int MaterialId { get; set; } public string MaterialName { get; set; } = string.Empty; public int BatchId { get; set; } public string BatchCode { get; set; } = string.Empty; public string SupplierReference { get; set; } = string.Empty; public DateTime ReceivedDate { get; set; } public DateTime? ExpiryDate { get; set; } public decimal InitialQty { get; set; } public decimal RemainingQty { get; set; } public decimal UnitCost { get; set; } }
public sealed class BranchMaterialDetailsRecord { public BranchMaterialRecord Material { get; set; } = new(); public List<BranchMaterialBatchRecord> Batches { get; set; } = new(); public List<BranchStockHistoryRecord> Movements { get; set; } = new(); }
public sealed class BranchStockHistoryRecord { public int LogId { get; set; } public string Username { get; set; } = string.Empty; public string Details { get; set; } = string.Empty; public DateTime CreatedAt { get; set; } }
public sealed class BranchSupplierRecord { public int SupplierId { get; set; } public string SupplierName { get; set; } = string.Empty; }
public sealed class AddBranchMaterialRequest { public string MaterialCode { get; set; } = string.Empty; public string MaterialName { get; set; } = string.Empty; public string Category { get; set; } = string.Empty; public string Unit { get; set; } = string.Empty; public decimal OpeningQuantity { get; set; } public decimal ReorderLevel { get; set; } public decimal UnitCost { get; set; } public int? SupplierId { get; set; } }
public sealed class StockAdjustmentRequest { public string Movement { get; set; } = string.Empty; public decimal Quantity { get; set; } public string? Reference { get; set; } public string Reason { get; set; } = string.Empty; }
public sealed class StockBatchMovementRequest { public string? Reference { get; set; } public int? SupplierId { get; set; } public string Reason { get; set; } = string.Empty; public string? Notes { get; set; } public List<StockBatchMovementLineRequest> Lines { get; set; } = new(); }
public sealed class StockBatchMovementLineRequest { public int MaterialId { get; set; } public decimal Quantity { get; set; } public decimal UnitCost { get; set; } public string? BatchCode { get; set; } public DateTime? ExpiryDate { get; set; } }
public sealed class ArchiveMaterialRequest { public bool Archived { get; set; } = true; }
public sealed class RestockRequest { public decimal Quantity { get; set; } public string Reason { get; set; } = string.Empty; }
