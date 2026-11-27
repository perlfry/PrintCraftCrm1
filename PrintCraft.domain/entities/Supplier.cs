namespace PrintCraft.domain.entities;

public class Supplier
{
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
