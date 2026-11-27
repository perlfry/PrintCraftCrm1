namespace PrintCraft.domain.entities;

public class SubscriptionAndPolicy
{
    public int SubscriptionAndPolicyId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string LicenseStatus { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public string TermsAndPrivacyText { get; set; } = string.Empty;
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
