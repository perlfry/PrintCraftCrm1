using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Services;

internal static class MaterialStockLedger
{
    public static decimal CalculateUsage(string unit, decimal width, decimal height, int quantity)
    {
        var normalizedUnit = (unit ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(".", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        var isAreaUnit = normalizedUnit is "sqft" or "squarefoot" or "squarefeet";
        var usage = isAreaUnit ? width * height / 144m * quantity : quantity;
        return Math.Round(usage, 3, MidpointRounding.AwayFromZero);
    }

    public static async Task ReceiveAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int branchId,
        int materialId,
        decimal quantity,
        decimal unitCost,
        string? batchCode,
        string? supplierReference,
        DateTime? expiryDate,
        string username,
        string? referenceCode,
        string notes,
        CancellationToken cancellationToken)
    {
        if (quantity <= 0m) throw new ArgumentOutOfRangeException(nameof(quantity), "Stock-in quantity must be greater than zero.");
        if (unitCost < 0m) throw new ArgumentOutOfRangeException(nameof(unitCost), "Unit cost cannot be negative.");

        await using (var update = new SqlCommand(@"UPDATE dbo.Materials WITH (UPDLOCK,ROWLOCK)
SET QuantityOnHand=QuantityOnHand+@Quantity,CurrentStock=CurrentStock+@Quantity,LastUpdatedAt=SYSUTCDATETIME()
WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1;", connection, transaction))
        {
            Add(update, "@Quantity", SqlDbType.Decimal, quantity, 18, 3);
            Add(update, "@MaterialId", SqlDbType.Int, materialId);
            Add(update, "@BranchId", SqlDbType.Int, branchId);
            if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException("The selected material is not active in this branch.");
        }

        int batchId;
        const string insertBatch = @"INSERT dbo.MaterialStockBatches
(BranchId,MaterialId,BatchCode,SupplierReference,ReceivedDate,ExpiryDate,InitialQty,RemainingQty,UnitCost,CreatedBy,CreatedAt)
VALUES(@BranchId,@MaterialId,@BatchCode,@SupplierReference,SYSUTCDATETIME(),@ExpiryDate,@Quantity,@Quantity,@UnitCost,@Username,SYSUTCDATETIME());
SELECT CONVERT(int,SCOPE_IDENTITY());";
        await using (var batch = new SqlCommand(insertBatch, connection, transaction))
        {
            Add(batch, "@BranchId", SqlDbType.Int, branchId);
            Add(batch, "@MaterialId", SqlDbType.Int, materialId);
            Add(batch, "@BatchCode", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(batchCode) ? null : batchCode.Trim(), 100);
            Add(batch, "@SupplierReference", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(supplierReference) ? null : supplierReference.Trim(), 150);
            Add(batch, "@ExpiryDate", SqlDbType.Date, expiryDate?.Date);
            Add(batch, "@Quantity", SqlDbType.Decimal, quantity, 18, 3);
            Add(batch, "@UnitCost", SqlDbType.Decimal, unitCost, 18, 4);
            Add(batch, "@Username", SqlDbType.NVarChar, username, 80);
            batchId = Convert.ToInt32(await batch.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        }

        var batchDetails = "Batch=" + (batchCode ?? batchId.ToString(CultureInfo.InvariantCulture));
        var movementNotes = string.IsNullOrWhiteSpace(notes) ? batchDetails : notes.Trim() + "; " + batchDetails;
        await RecordMovementAsync(connection, transaction, branchId, materialId, batchId, "Stock In", quantity,
            referenceCode, movementNotes, username, cancellationToken);
    }

    public static async Task ConsumeForOrderAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int printOrderId,
        int branchId,
        int materialId,
        decimal quantity,
        string ticketNumber,
        string username,
        CancellationToken cancellationToken)
    {
        await using (var exists = new SqlCommand("SELECT COUNT(1) FROM dbo.MaterialOrderConsumptions WITH (UPDLOCK,HOLDLOCK) WHERE PrintOrderId=@PrintOrderId;", connection, transaction))
        {
            Add(exists, "@PrintOrderId", SqlDbType.Int, printOrderId);
            if (Convert.ToInt32(await exists.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0) return;
        }

        await ConsumeFifoAsync(connection, transaction, branchId, materialId, quantity, "Production Usage", ticketNumber,
            "Auto-deducted for Ticket " + ticketNumber, username, cancellationToken);

        await using var marker = new SqlCommand(@"INSERT dbo.MaterialOrderConsumptions(PrintOrderId,BranchId,MaterialId,Quantity,CreatedAt)
VALUES(@PrintOrderId,@BranchId,@MaterialId,@Quantity,SYSUTCDATETIME());", connection, transaction);
        Add(marker, "@PrintOrderId", SqlDbType.Int, printOrderId);
        Add(marker, "@BranchId", SqlDbType.Int, branchId);
        Add(marker, "@MaterialId", SqlDbType.Int, materialId);
        Add(marker, "@Quantity", SqlDbType.Decimal, quantity, 18, 3);
        await marker.ExecuteNonQueryAsync(cancellationToken);
    }

    public static async Task EnsureAvailableAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int branchId,
        int materialId,
        decimal quantity,
        CancellationToken cancellationToken)
    {
        if (quantity <= 0m) throw new ArgumentOutOfRangeException(nameof(quantity), "Material usage must be greater than zero.");

        decimal quantityOnHand;
        decimal currentStock;
        await using (var lockMaterial = new SqlCommand("SELECT QuantityOnHand,CurrentStock FROM dbo.Materials WITH (UPDLOCK,HOLDLOCK) WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1;", connection, transaction))
        {
            Add(lockMaterial, "@MaterialId", SqlDbType.Int, materialId);
            Add(lockMaterial, "@BranchId", SqlDbType.Int, branchId);
            await using var reader = await lockMaterial.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                throw new InvalidOperationException("The selected material is not active in this branch.");
            quantityOnHand = reader.GetDecimal(0);
            currentStock = reader.GetDecimal(1);
        }

        await using var availableCommand = new SqlCommand(@"SELECT COALESCE(SUM(RemainingQty),0)
FROM dbo.MaterialStockBatches WITH (UPDLOCK,HOLDLOCK)
WHERE BranchId=@BranchId AND MaterialId=@MaterialId AND RemainingQty>0 AND ISNULL(IsArchived,0)=0
AND (ExpiryDate IS NULL OR ExpiryDate>=CONVERT(date,GETDATE()));", connection, transaction);
        Add(availableCommand, "@BranchId", SqlDbType.Int, branchId);
        Add(availableCommand, "@MaterialId", SqlDbType.Int, materialId);
        var available = Convert.ToDecimal(await availableCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        if (available < quantity || quantityOnHand < quantity || currentStock < quantity)
            throw new InvalidOperationException("Insufficient active FIFO batch stock. Available: " + Math.Min(available, Math.Min(quantityOnHand, currentStock)).ToString("0.###", CultureInfo.InvariantCulture) + "; requested: " + quantity.ToString("0.###", CultureInfo.InvariantCulture) + ".");
    }

    public static async Task ConsumeFifoAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        int branchId,
        int materialId,
        decimal quantity,
        string movementType,
        string? referenceCode,
        string notes,
        string username,
        CancellationToken cancellationToken)
    {
        if (quantity <= 0m) throw new ArgumentOutOfRangeException(nameof(quantity), "Stock-out quantity must be greater than zero.");

        await using (var lockMaterial = new SqlCommand("SELECT MaterialId FROM dbo.Materials WITH (UPDLOCK,HOLDLOCK) WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1;", connection, transaction))
        {
            Add(lockMaterial, "@MaterialId", SqlDbType.Int, materialId);
            Add(lockMaterial, "@BranchId", SqlDbType.Int, branchId);
            if (await lockMaterial.ExecuteScalarAsync(cancellationToken) == null)
                throw new InvalidOperationException("The selected material is not active in this branch.");
        }

        var batches = new List<StockBatch>();
        await using (var select = new SqlCommand(@"SELECT BatchId,BatchCode,RemainingQty
FROM dbo.MaterialStockBatches WITH (UPDLOCK,HOLDLOCK)
WHERE BranchId=@BranchId AND MaterialId=@MaterialId AND RemainingQty>0
AND ISNULL(IsArchived,0)=0
AND (ExpiryDate IS NULL OR ExpiryDate>=CONVERT(date,GETDATE()))
ORDER BY CASE WHEN ExpiryDate IS NULL THEN 1 ELSE 0 END,ExpiryDate,ReceivedDate,BatchId;", connection, transaction))
        {
            Add(select, "@BranchId", SqlDbType.Int, branchId);
            Add(select, "@MaterialId", SqlDbType.Int, materialId);
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                batches.Add(new StockBatch(reader.GetInt32(0), reader.IsDBNull(1) ? string.Empty : reader.GetString(1), reader.GetDecimal(2)));
        }

        var available = batches.Sum(batch => batch.RemainingQty);
        if (available < quantity)
            throw new InvalidOperationException("Insufficient active FIFO batch stock. Available: " + available.ToString("0.###", CultureInfo.InvariantCulture) + "; requested: " + quantity.ToString("0.###", CultureInfo.InvariantCulture) + ".");

        await using (var updateMaterial = new SqlCommand(@"UPDATE dbo.Materials WITH (UPDLOCK,ROWLOCK)
SET QuantityOnHand=QuantityOnHand-@Quantity,CurrentStock=CurrentStock-@Quantity,LastUpdatedAt=SYSUTCDATETIME()
WHERE MaterialId=@MaterialId AND BranchId=@BranchId AND IsActive=1 AND QuantityOnHand>=@Quantity AND CurrentStock>=@Quantity;", connection, transaction))
        {
            Add(updateMaterial, "@Quantity", SqlDbType.Decimal, quantity, 18, 3);
            Add(updateMaterial, "@MaterialId", SqlDbType.Int, materialId);
            Add(updateMaterial, "@BranchId", SqlDbType.Int, branchId);
            if (await updateMaterial.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException("Material stock is no longer sufficient for this movement.");
        }

        var remaining = quantity;
        foreach (var batch in batches)
        {
            if (remaining <= 0m) break;
            var consumed = Math.Min(remaining, batch.RemainingQty);
            await using (var updateBatch = new SqlCommand("UPDATE dbo.MaterialStockBatches SET RemainingQty=RemainingQty-@Quantity WHERE BatchId=@BatchId AND BranchId=@BranchId AND RemainingQty>=@Quantity;", connection, transaction))
            {
                Add(updateBatch, "@Quantity", SqlDbType.Decimal, consumed, 18, 3);
                Add(updateBatch, "@BatchId", SqlDbType.Int, batch.BatchId);
                Add(updateBatch, "@BranchId", SqlDbType.Int, branchId);
                if (await updateBatch.ExecuteNonQueryAsync(cancellationToken) != 1)
                    throw new InvalidOperationException("A FIFO batch changed while stock was being consumed.");
            }
            var batchDetails = string.IsNullOrWhiteSpace(batch.BatchCode) ? "BatchId=" + batch.BatchId.ToString(CultureInfo.InvariantCulture) : "Batch=" + batch.BatchCode;
            await RecordMovementAsync(connection, transaction, branchId, materialId, batch.BatchId, movementType, consumed,
                referenceCode, notes + "; " + batchDetails + "; batch quantity=" + consumed.ToString("0.###", CultureInfo.InvariantCulture), username, cancellationToken);
            remaining -= consumed;
        }
    }

    private static async Task RecordMovementAsync(SqlConnection connection, SqlTransaction transaction, int branchId,
        int materialId, int batchId, string movementType, decimal quantity, string? referenceCode, string notes,
        string username, CancellationToken cancellationToken)
    {
        await using var movement = new SqlCommand(@"INSERT dbo.MaterialMovements(MaterialId,BranchId,BatchId,MovementType,Quantity,ReferenceCode,Notes,CreatedBy,CreatedAt)
VALUES(@MaterialId,@BranchId,@BatchId,@MovementType,@Quantity,@ReferenceCode,@Notes,@Username,SYSUTCDATETIME());", connection, transaction);
        Add(movement, "@MaterialId", SqlDbType.Int, materialId);
        Add(movement, "@BranchId", SqlDbType.Int, branchId);
        Add(movement, "@BatchId", SqlDbType.Int, batchId);
        Add(movement, "@MovementType", SqlDbType.NVarChar, movementType, 40);
        Add(movement, "@Quantity", SqlDbType.Decimal, quantity, 18, 3);
        Add(movement, "@ReferenceCode", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(referenceCode) ? null : referenceCode.Trim(), 100);
        Add(movement, "@Notes", SqlDbType.NVarChar, notes.Length > 500 ? notes[..500] : notes, 500);
        Add(movement, "@Username", SqlDbType.NVarChar, username, 80);
        await movement.ExecuteNonQueryAsync(cancellationToken);
    }

    private static SqlParameter Add(SqlCommand command, string name, SqlDbType type, object? value,
        int size = 0, byte scale = 0)
    {
        var parameter = size == 0 ? command.Parameters.Add(name, type) : command.Parameters.Add(name, type, size);
        if (type == SqlDbType.Decimal) { parameter.Precision = 18; parameter.Scale = scale; }
        parameter.Value = value ?? DBNull.Value;
        return parameter;
    }

    private sealed class StockBatch
    {
        public int BatchId { get; }
        public string BatchCode { get; }
        public decimal RemainingQty { get; }
        public StockBatch(int batchId, string batchCode, decimal remainingQty)
        { BatchId = batchId; BatchCode = batchCode; RemainingQty = remainingQty; }
    }
}
