namespace PrintCraft.domain.entities;

public class TenantStaffUser
{
    public int StaffUserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class TenantClient
{
    public int ClientId { get; set; }
    public string ClientCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? ContactNumber { get; set; }
    public string? EmailAddress { get; set; }
    public string? Address { get; set; }
    public int LoyaltyPoints { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class TenantMaterial
{
    public int MaterialId { get; set; }
    public string MaterialCode { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal UnitCost { get; set; }
    public decimal QuantityOnHand { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime LastUpdatedAt { get; set; }
}

public class TenantPromo
{
    public int PromoId { get; set; }
    public string PromoCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class TenantEnquiry
{
    public int EnquiryId { get; set; }
    public string EnquiryCode { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string ProductCategory { get; set; } = string.Empty;
    public string Specifications { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? FollowUpDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsArchived { get; set; }
}

public class TenantPrintOrder
{
    public int PrintOrderId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int MaterialId { get; set; }
    public string ProductCategory { get; set; } = string.Empty;
    public string Specifications { get; set; } = string.Empty;
    public decimal WidthInches { get; set; }
    public decimal HeightInches { get; set; }
    public int Quantity { get; set; }
    public string ArtworkNotes { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TenantPaymentTransaction
{
    public int PaymentTransactionId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int PrintOrderId { get; set; }
    public int? PromoId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal PromoDiscount { get; set; }
    public int LoyaltyPointsRedeemed { get; set; }
    public decimal NetTotal { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal ChangeAmount { get; set; }
    public decimal BalanceRemaining { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
}

public class TenantFeedbackComplaint
{
    public int FeedbackId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int? PrintOrderId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ResolutionStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class TenantCustomerNotification
{
    public int NotificationId { get; set; }
    public int ClientId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
