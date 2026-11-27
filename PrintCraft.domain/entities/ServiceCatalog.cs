namespace PrintCraft.domain.entities;

public class ServiceCatalog
{
    public int ServiceCatalogId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ProductCategory { get; set; } = string.Empty;
    public string PricingUnit { get; set; } = string.Empty;
    public decimal BaseUnitPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
