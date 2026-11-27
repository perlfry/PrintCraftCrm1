namespace PrintCraft.domain.entities;

public class Enquiry
{
    public int EnquiryId { get; set; }
    public int BranchId { get; set; }
    public int ClientId { get; set; }
    public int CreatedByStaffId { get; set; }
    public string SpecificationsJson { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? FollowUpDate { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
