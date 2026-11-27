namespace PrintCraft.domain.entities;

public class PaymentTransaction
{
    public int PaymentTransactionId { get; set; }
    public int BranchId { get; set; }
    public int PrintOrderId { get; set; }
    public int ProcessedByStaffId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public int? ApprovedByManagerId { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
