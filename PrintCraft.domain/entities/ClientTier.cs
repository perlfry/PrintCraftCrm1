namespace PrintCraft.domain.entities;

public class ClientTier
{
    public int ClientTierId { get; set; }
    public string TierName { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public decimal MaxCreditLimit { get; set; }
    public int PaymentTermsDays { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
