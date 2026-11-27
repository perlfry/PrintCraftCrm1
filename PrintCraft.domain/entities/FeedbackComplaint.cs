namespace PrintCraft.domain.entities;

public class FeedbackComplaint
{
    public int FeedbackComplaintId { get; set; }
    public int BranchId { get; set; }
    public int ClientId { get; set; }
    public int? PrintOrderId { get; set; }
    public int LoggedByStaffId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ResolutionStatus { get; set; } = string.Empty;
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
