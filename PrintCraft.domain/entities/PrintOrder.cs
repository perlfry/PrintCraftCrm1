namespace PrintCraft.domain.entities;

public class PrintOrder
{
    public int PrintOrderId { get; set; }
    public int BranchId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int ServiceCatalogId { get; set; }
    public int? PromoId { get; set; }
    public int? AssignedStaffId { get; set; }
    public int? PrintEquipmentId { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public double WidthInches { get; set; }
    public double HeightInches { get; set; }
    public int Quantity { get; set; }
    public string ArtworkFilePath { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? FileIssueNote { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public int LoyaltyPointsUsed { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime DueDate { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
