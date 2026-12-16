using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/approvals")]
public sealed class BranchManagerApprovalsController : BranchManagerControllerBase
{
    public BranchManagerApprovalsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetRequests([FromQuery] string? status, [FromQuery] string? requestType, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        try
        {
            var requestedStatus = string.IsNullOrWhiteSpace(status) ? "Pending" : status.Trim();
            if (requestedStatus != "Pending" && requestedStatus != "Approved" && requestedStatus != "Rejected" && requestedStatus != "All") return BadRequest(new { error = "Choose a supported override status." });
            var requestedType = string.IsNullOrWhiteSpace(requestType) ? "All" : requestType.Trim();
            if (requestedType != "All" && requestedType != "Void" && requestedType != "Refund") return BadRequest(new { error = "Choose All, Void, or Refund." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT r.RequestId AS OverrideRequestId,N'OV-'+RIGHT(N'000'+CONVERT(NVARCHAR(10),r.RequestId),3) AS RequestCode,r.TicketNumber,r.InvoiceCode AS InvoiceNumber,r.Amount,r.RequestedBy,r.RequestType,r.Reason,r.CreatedAt AS RequestedAt,r.Status,COALESCE(payment.PaymentMethod,N'') AS PaymentMethod
FROM dbo.VoidRefundRequests r OUTER APPLY(SELECT TOP (1) p.PaymentMethod FROM dbo.PaymentTransactions p WHERE p.InvoiceNumber=r.InvoiceCode ORDER BY p.PaymentTransactionId DESC) payment
WHERE r.BranchId=@BranchId AND (@Status=N'All' OR r.Status=@Status) AND (@RequestType=N'All' OR r.RequestType=@RequestType)
AND (@Search=N'' OR N'OV-'+RIGHT(N'000'+CONVERT(NVARCHAR(10),r.RequestId),3) LIKE @Like OR CONVERT(NVARCHAR(10),r.RequestId) LIKE REPLACE(@Like,N'#',N'') OR r.TicketNumber LIKE @Like OR r.InvoiceCode LIKE @Like OR r.RequestedBy LIKE @Like OR r.Reason LIKE @Like)
ORDER BY CASE WHEN r.Status=N'Pending' THEN 0 ELSE 1 END,r.CreatedAt DESC;";
            await using var command = new SqlCommand(sql, manager.Connection); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Status", SqlDbType.NVarChar, requestedStatus, 20); Add(command, "@RequestType", SqlDbType.NVarChar, requestedType, 20);
            var term = search?.Trim() ?? string.Empty; Add(command, "@Search", SqlDbType.NVarChar, term, 200); Add(command, "@Like", SqlDbType.NVarChar, term.Length == 0 ? string.Empty : "%" + term + "%", 202);
            return Ok(await ReadListAsync(command, reader => new BranchApprovalRecord { OverrideRequestId = Integer(reader, 0), RequestCode = Text(reader, 1), TicketNumber = Text(reader, 2), InvoiceNumber = Text(reader, 3), Amount = Decimal(reader, 4), RequestedBy = Text(reader, 5), RequestType = Text(reader, 6), Reason = Text(reader, 7), RequestedAt = NullableDate(reader, 8), Status = Text(reader, 9), PaymentMethod = Text(reader, 10) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branch approval requests could not be loaded"); }
    }

    [HttpPost("{requestId:int}/decision")]
    public async Task<IActionResult> Review(int requestId, [FromBody] BranchApprovalDecisionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || (request.Decision != "Approved" && request.Decision != "Rejected")) return BadRequest(new { error = "Choose approve or reject." });
            if (string.IsNullOrWhiteSpace(request.Note) || request.Note.Trim().Length > 250) return BadRequest(new { error = "A manager decision note of 1-250 characters is required." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            const string readSql = @"SELECT r.InvoiceCode,r.RequestType,r.Amount,r.TicketNumber,p.PaymentTransactionId,p.PrintOrderId,p.AmountPaid,p.NetTotal,p.TierMultiplier,o.ClientId,o.Status,o.ProductionStatus,o.ProductionStartedAt
FROM dbo.VoidRefundRequests r WITH(UPDLOCK,HOLDLOCK)
LEFT JOIN dbo.PaymentTransactions p WITH(UPDLOCK,HOLDLOCK) ON p.InvoiceNumber=r.InvoiceCode
LEFT JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId AND o.BranchId=r.BranchId
WHERE r.RequestId=@Id AND r.BranchId=@BranchId AND r.Status=N'Pending';";
            string invoiceCode, requestType, ticket; decimal amount, paid = 0, netTotal = 0, multiplier = 1; int paymentId = 0, orderId = 0, clientId = 0; bool hasPayment, productionStarted; string orderStatus, productionStatus;
            await using (var read = new SqlCommand(readSql, manager.Connection, transaction))
            {
                Add(read, "@Id", SqlDbType.Int, requestId); Add(read, "@BranchId", SqlDbType.Int, manager.BranchId);
                await using var reader = await read.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return NotFound(new { error = "The request is no longer pending in this branch." });
                invoiceCode = Text(reader, 0); requestType = Text(reader, 1); amount = Decimal(reader, 2); ticket = Text(reader, 3); hasPayment = !reader.IsDBNull(4) && !reader.IsDBNull(5);
                orderStatus = Text(reader, 10); productionStatus = Text(reader, 11); productionStarted = !reader.IsDBNull(12);
                if (hasPayment) { paymentId = Integer(reader, 4); orderId = Integer(reader, 5); paid = Decimal(reader, 6); netTotal = Decimal(reader, 7); multiplier = reader.IsDBNull(8) ? 1m : Decimal(reader, 8); clientId = Integer(reader, 9); }
            }
            var canUseActions = await SubscriptionFeatureAccess.CanUseActionsAsync(manager.Connection, manager.BranchId, transaction, cancellationToken);
            if (request.Decision == "Approved")
            {
                if (!hasPayment) return BadRequest(new { error = "The invoice was not found in this branch." });
                if (requestType == "Void")
                {
                    if (paid > 0) return BadRequest(new { error = "This invoice has been paid; submit a refund request instead." });
                    if (string.Equals(orderStatus, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(productionStatus, "Completed", StringComparison.OrdinalIgnoreCase)) return Conflict(new { error = "A completed order cannot be voided. Submit a refund request instead." });
                    if (!productionStarted) await RestoreUnusedStockAsync(manager.Connection, transaction, orderId, manager.BranchId, ticket, manager.Username, cancellationToken);
                    await using (var invoice = new SqlCommand("UPDATE dbo.PaymentTransactions SET AmountPaid=0,ChangeAmount=0,BalanceRemaining=0,InvoiceStatus=N'Voided' WHERE PaymentTransactionId=@PaymentId; UPDATE dbo.PrintOrders SET Status=N'Voided',ProductionStatus=N'Cancelled',PaymentStatus=N'Voided',UpdatedAt=SYSUTCDATETIME() WHERE PrintOrderId=@OrderId AND BranchId=@BranchId;", manager.Connection, transaction))
                    {
                        Add(invoice, "@PaymentId", SqlDbType.Int, paymentId); Add(invoice, "@OrderId", SqlDbType.Int, orderId); Add(invoice, "@BranchId", SqlDbType.Int, manager.BranchId); await invoice.ExecuteNonQueryAsync(cancellationToken);
                    }
                }
                else if (requestType == "Refund")
                {
                    if (amount <= 0 || amount > paid) return BadRequest(new { error = "The approved refund amount exceeds the amount currently paid." });
                    var remainingPaid = paid - amount; var invoiceStatus = remainingPaid <= 0 ? "Refunded" : "Partially Refunded";
                    await using (var update = new SqlCommand("INSERT dbo.Payments(PaymentTransactionId,PrintOrderId,BranchId,Amount,Method,ReferenceNo,CreatedBy,CreatedAt) VALUES(@PaymentId,@OrderId,@BranchId,@Amount,N'Refund',@Reference,@Actor,SYSUTCDATETIME()); UPDATE dbo.PaymentTransactions SET AmountPaid=@Remaining,ChangeAmount=0,BalanceRemaining=CASE WHEN NetTotal>@Remaining THEN NetTotal-@Remaining ELSE 0 END,InvoiceStatus=@Status WHERE PaymentTransactionId=@PaymentId;", manager.Connection, transaction))
                    {
                        Add(update, "@PaymentId", SqlDbType.Int, paymentId); Add(update, "@OrderId", SqlDbType.Int, orderId); Add(update, "@BranchId", SqlDbType.Int, manager.BranchId); Add(update, "@Amount", SqlDbType.Decimal, -amount); Add(update, "@Reference", SqlDbType.NVarChar, "OV-" + requestId.ToString("D6", CultureInfo.InvariantCulture), 50); Add(update, "@Actor", SqlDbType.NVarChar, manager.Username, 80); Add(update, "@Remaining", SqlDbType.Decimal, remainingPaid); Add(update, "@Status", SqlDbType.NVarChar, invoiceStatus, 30); await update.ExecuteNonQueryAsync(cancellationToken);
                    }
                    var points = canUseActions ? Convert.ToInt32(Math.Floor(Math.Floor(amount / 100m) * multiplier), CultureInfo.InvariantCulture) : 0;
                    if (canUseActions)
                    {
                        await using (var loyalty = new SqlCommand(@"UPDATE c SET LoyaltyPoints=CASE WHEN c.LoyaltyPoints>=@Points THEN c.LoyaltyPoints-@Points ELSE 0 END,LifetimeSpend=CASE WHEN ISNULL(c.LifetimeSpend,0)>=@Amount THEN ISNULL(c.LifetimeSpend,0)-@Amount ELSE 0 END FROM dbo.Clients c WHERE c.ClientId=@ClientId;
IF @Points>0 INSERT dbo.LoyaltyTransactions(ClientId,PrintOrderId,PaymentTransactionId,Points,TransactionType,Details,CreatedAt) VALUES(@ClientId,@OrderId,@PaymentId,-@Points,N'Refund Reversal',@Details,SYSUTCDATETIME());", manager.Connection, transaction))
                        {
                            Add(loyalty, "@Points", SqlDbType.Int, points); Add(loyalty, "@Amount", SqlDbType.Decimal, amount); Add(loyalty, "@ClientId", SqlDbType.Int, clientId); Add(loyalty, "@OrderId", SqlDbType.Int, orderId); Add(loyalty, "@PaymentId", SqlDbType.Int, paymentId); Add(loyalty, "@Details", SqlDbType.NVarChar, "Refund reversal " + invoiceCode, 200); await loyalty.ExecuteNonQueryAsync(cancellationToken);
                        }
                    }
                    else await using (var lifetimeSpend = new SqlCommand("UPDATE dbo.Clients SET LifetimeSpend=CASE WHEN ISNULL(LifetimeSpend,0)>=@Amount THEN ISNULL(LifetimeSpend,0)-@Amount ELSE 0 END WHERE ClientId=@ClientId;", manager.Connection, transaction))
                    {
                        Add(lifetimeSpend, "@Amount", SqlDbType.Decimal, amount); Add(lifetimeSpend, "@ClientId", SqlDbType.Int, clientId); await lifetimeSpend.ExecuteNonQueryAsync(cancellationToken);
                    }
                }
                else return BadRequest(new { error = "Unsupported request type." });
                const string paymentStatusSql = @"UPDATE dbo.PrintOrders SET
Status=CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId AND ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')) THEN CASE WHEN EXISTS(SELECT 1 FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId AND InvoiceStatus=N'Refunded') THEN N'Refunded' ELSE N'Voided' END ELSE Status END,
PaymentStatus=CASE WHEN NOT EXISTS(SELECT 1 FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId AND ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')) THEN CASE WHEN EXISTS(SELECT 1 FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId AND InvoiceStatus=N'Refunded') THEN N'Refunded' ELSE N'Voided' END
WHEN ISNULL((SELECT SUM(CASE WHEN ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN AmountPaid ELSE 0 END) FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId),0)>=ISNULL((SELECT MAX(CASE WHEN ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN NetTotal END) FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId),TotalAmount) THEN N'Paid'
WHEN ISNULL((SELECT SUM(CASE WHEN ISNULL(InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') THEN AmountPaid ELSE 0 END) FROM dbo.PaymentTransactions WHERE PrintOrderId=@OrderId),0)>0 THEN N'Partial' ELSE N'Unpaid' END,UpdatedAt=SYSUTCDATETIME() WHERE PrintOrderId=@OrderId AND BranchId=@BranchId;";
                await using (var status = new SqlCommand(paymentStatusSql, manager.Connection, transaction)) { Add(status, "@OrderId", SqlDbType.Int, orderId); Add(status, "@BranchId", SqlDbType.Int, manager.BranchId); await status.ExecuteNonQueryAsync(cancellationToken); }
            }
            await using (var updateRequest = new SqlCommand("UPDATE dbo.VoidRefundRequests SET Status=@Decision,OverrideNote=@Note,ApprovedBy=@Username WHERE RequestId=@Id AND BranchId=@BranchId AND Status=N'Pending';", manager.Connection, transaction))
            {
                Add(updateRequest, "@Decision", SqlDbType.NVarChar, request.Decision, 20); Add(updateRequest, "@Note", SqlDbType.NVarChar, request.Note.Trim(), 250); Add(updateRequest, "@Username", SqlDbType.NVarChar, manager.Username, 80); Add(updateRequest, "@Id", SqlDbType.Int, requestId); Add(updateRequest, "@BranchId", SqlDbType.Int, manager.BranchId);
                if (await updateRequest.ExecuteNonQueryAsync(cancellationToken) != 1) return Conflict(new { error = "The request changed before it could be reviewed." });
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Voids & Refunds", request.Decision, manager.BranchName + ": " + requestType + " invoice " + invoiceCode + " (ticket " + ticket + ") " + request.Decision.ToLowerInvariant() + "; amount PHP " + amount.ToString(CultureInfo.InvariantCulture) + "; note: " + request.Note.Trim());
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true, status = request.Decision });
        }
        catch (Exception exception) { return ServiceError(exception, "Override decision could not be saved"); }
    }

    private static async Task RestoreUnusedStockAsync(SqlConnection connection, SqlTransaction transaction, int orderId, int branchId, string ticketNumber, string username, CancellationToken cancellationToken)
    {
        int materialId;
        decimal quantity;
        await using (var consumption = new SqlCommand("SELECT MaterialId,Quantity FROM dbo.MaterialOrderConsumptions WITH(UPDLOCK,HOLDLOCK) WHERE PrintOrderId=@OrderId AND BranchId=@BranchId;", connection, transaction))
        {
            Add(consumption, "@OrderId", SqlDbType.Int, orderId); Add(consumption, "@BranchId", SqlDbType.Int, branchId);
            await using var reader = await consumption.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return;
            materialId = Integer(reader, 0); quantity = Decimal(reader, 1);
        }

        var batches = new List<(int BatchId, decimal Quantity)>();
        await using (var movements = new SqlCommand("SELECT BatchId,SUM(Quantity) FROM dbo.MaterialMovements WITH(UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND MaterialId=@MaterialId AND MovementType=N'Production Usage' AND ReferenceCode=@Ticket AND BatchId IS NOT NULL GROUP BY BatchId ORDER BY BatchId;", connection, transaction))
        {
            Add(movements, "@BranchId", SqlDbType.Int, branchId); Add(movements, "@MaterialId", SqlDbType.Int, materialId); Add(movements, "@Ticket", SqlDbType.NVarChar, ticketNumber, 100);
            await using var reader = await movements.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) batches.Add((Integer(reader, 0), Decimal(reader, 1)));
        }

        await using (var updateMaterial = new SqlCommand("UPDATE dbo.Materials SET QuantityOnHand=QuantityOnHand+@Quantity,CurrentStock=CurrentStock+@Quantity,LastUpdatedAt=SYSUTCDATETIME() WHERE MaterialId=@MaterialId AND BranchId=@BranchId;", connection, transaction))
        {
            Add(updateMaterial, "@Quantity", SqlDbType.Decimal, quantity); Add(updateMaterial, "@MaterialId", SqlDbType.Int, materialId); Add(updateMaterial, "@BranchId", SqlDbType.Int, branchId);
            if (await updateMaterial.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The consumed material record could not be restored for the voided order.");
        }

        var remaining = quantity;
        foreach (var batch in batches)
        {
            if (remaining <= 0m) break;
            var restored = Math.Min(remaining, batch.Quantity);
            await using var updateBatch = new SqlCommand("UPDATE dbo.MaterialStockBatches SET RemainingQty=RemainingQty+@Quantity WHERE BatchId=@BatchId AND BranchId=@BranchId AND MaterialId=@MaterialId;", connection, transaction);
            Add(updateBatch, "@Quantity", SqlDbType.Decimal, restored); Add(updateBatch, "@BatchId", SqlDbType.Int, batch.BatchId); Add(updateBatch, "@BranchId", SqlDbType.Int, branchId); Add(updateBatch, "@MaterialId", SqlDbType.Int, materialId);
            if (await updateBatch.ExecuteNonQueryAsync(cancellationToken) == 1)
            {
                await InsertStockReversalAsync(connection, transaction, branchId, materialId, batch.BatchId, restored, ticketNumber, username, cancellationToken);
                remaining -= restored;
            }
        }

        if (remaining > 0m)
        {
            int batchId;
            await using (var insertBatch = new SqlCommand(@"INSERT dbo.MaterialStockBatches(BranchId,MaterialId,BatchCode,SupplierReference,ReceivedDate,ExpiryDate,InitialQty,RemainingQty,UnitCost,CreatedBy,CreatedAt)
SELECT @BranchId,@MaterialId,CONCAT(N'VOID-',@Ticket),N'Void restoration',SYSUTCDATETIME(),NULL,@Quantity,@Quantity,m.UnitCost,@Username,SYSUTCDATETIME() FROM dbo.Materials m WHERE m.MaterialId=@MaterialId AND m.BranchId=@BranchId;
SELECT CONVERT(int,SCOPE_IDENTITY());", connection, transaction))
            {
                Add(insertBatch, "@BranchId", SqlDbType.Int, branchId); Add(insertBatch, "@MaterialId", SqlDbType.Int, materialId); Add(insertBatch, "@Ticket", SqlDbType.NVarChar, ticketNumber, 50); Add(insertBatch, "@Quantity", SqlDbType.Decimal, remaining); Add(insertBatch, "@Username", SqlDbType.NVarChar, username, 80);
                var batchValue = await insertBatch.ExecuteScalarAsync(cancellationToken);
                if (batchValue == null || batchValue == DBNull.Value) throw new InvalidOperationException("A restoration batch could not be created for the voided order.");
                batchId = Convert.ToInt32(batchValue, CultureInfo.InvariantCulture);
            }
            await InsertStockReversalAsync(connection, transaction, branchId, materialId, batchId, remaining, ticketNumber, username, cancellationToken);
        }
    }

    private static async Task InsertStockReversalAsync(SqlConnection connection, SqlTransaction transaction, int branchId, int materialId, int batchId, decimal quantity, string ticketNumber, string username, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("INSERT dbo.MaterialMovements(MaterialId,BranchId,BatchId,MovementType,Quantity,ReferenceCode,Notes,CreatedBy,CreatedAt) VALUES(@MaterialId,@BranchId,@BatchId,N'Void Reversal',@Quantity,@Ticket,N'Unused FIFO stock restored after approved void',@Username,SYSUTCDATETIME());", connection, transaction);
        Add(command, "@MaterialId", SqlDbType.Int, materialId); Add(command, "@BranchId", SqlDbType.Int, branchId); Add(command, "@BatchId", SqlDbType.Int, batchId); Add(command, "@Quantity", SqlDbType.Decimal, quantity); Add(command, "@Ticket", SqlDbType.NVarChar, ticketNumber, 100); Add(command, "@Username", SqlDbType.NVarChar, username, 80);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

public sealed class BranchApprovalDecisionRequest { public string Decision { get; set; } = string.Empty; public string Note { get; set; } = string.Empty; }
