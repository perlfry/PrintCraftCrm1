namespace PrintCraft.domain.entities;

public class CustomerNotification
{
    public int CustomerNotificationId { get; set; }
    public int PrintOrderId { get; set; }
    public int ClientId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string DeliveryStatus { get; set; } = string.Empty;
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
}
