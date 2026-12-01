using Microsoft.EntityFrameworkCore;
using PrintCraft.domain.entities;

namespace PrintCraft.infrastructure.data;

public class TenantCrmDbContext : DbContext
{
    public TenantCrmDbContext(DbContextOptions<TenantCrmDbContext> options) : base(options)
    {
    }

    public DbSet<TenantStaffUser> StaffUsers => Set<TenantStaffUser>();
    public DbSet<TenantClient> Clients => Set<TenantClient>();
    public DbSet<TenantMaterial> Materials => Set<TenantMaterial>();
    public DbSet<TenantPromo> Promos => Set<TenantPromo>();
    public DbSet<TenantEnquiry> Enquiries => Set<TenantEnquiry>();
    public DbSet<TenantPrintOrder> PrintOrders => Set<TenantPrintOrder>();
    public DbSet<TenantPaymentTransaction> PaymentTransactions => Set<TenantPaymentTransaction>();
    public DbSet<TenantFeedbackComplaint> FeedbackComplaints => Set<TenantFeedbackComplaint>();
    public DbSet<TenantCustomerNotification> CustomerNotifications => Set<TenantCustomerNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantStaffUser>(entity =>
        {
            entity.ToTable("StaffUsers");
            entity.HasKey(user => user.StaffUserId);
            entity.HasIndex(user => user.Username).IsUnique();
            entity.Property(user => user.Username).HasMaxLength(50).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(user => user.FirstName).HasMaxLength(80).IsRequired();
            entity.Property(user => user.MiddleName).HasMaxLength(80);
            entity.Property(user => user.LastName).HasMaxLength(80).IsRequired();
            entity.Property(user => user.RoleName).HasMaxLength(50).IsRequired();
            entity.Property(user => user.CreatedAt).HasColumnType("datetime2");
        });

        modelBuilder.Entity<TenantClient>(entity =>
        {
            entity.ToTable("Clients");
            entity.HasKey(client => client.ClientId);
            entity.HasIndex(client => client.ClientCode).IsUnique();
            entity.Property(client => client.ClientCode).HasMaxLength(50).IsRequired();
            entity.Property(client => client.FirstName).HasMaxLength(80).IsRequired();
            entity.Property(client => client.MiddleName).HasMaxLength(80);
            entity.Property(client => client.LastName).HasMaxLength(80).IsRequired();
            entity.Property(client => client.CompanyName).HasMaxLength(150);
            entity.Property(client => client.ContactNumber).HasMaxLength(50);
            entity.Property(client => client.EmailAddress).HasMaxLength(150);
            entity.Property(client => client.Address).HasMaxLength(300);
            entity.Property(client => client.CreatedAt).HasColumnType("datetime2");
        });

        modelBuilder.Entity<TenantMaterial>(entity =>
        {
            entity.ToTable("Materials");
            entity.HasKey(material => material.MaterialId);
            entity.HasIndex(material => material.MaterialCode).IsUnique();
            entity.Property(material => material.MaterialCode).HasMaxLength(50).IsRequired();
            entity.Property(material => material.MaterialName).HasMaxLength(120).IsRequired();
            entity.Property(material => material.Category).HasMaxLength(80).IsRequired();
            entity.Property(material => material.UnitOfMeasure).HasMaxLength(30).IsRequired();
            entity.Property(material => material.UnitCost).HasColumnType("decimal(18,2)");
            entity.Property(material => material.QuantityOnHand).HasColumnType("decimal(18,2)");
            entity.Property(material => material.ReorderLevel).HasColumnType("decimal(18,2)");
            entity.Property(material => material.LastUpdatedAt).HasColumnType("datetime2");
        });

        modelBuilder.Entity<TenantPromo>(entity =>
        {
            entity.ToTable("Promos");
            entity.HasKey(promo => promo.PromoId);
            entity.HasIndex(promo => promo.PromoCode).IsUnique();
            entity.Property(promo => promo.PromoCode).HasMaxLength(50).IsRequired();
            entity.Property(promo => promo.Description).HasMaxLength(250).IsRequired();
            entity.Property(promo => promo.DiscountPercent).HasColumnType("decimal(5,2)");
            entity.Property(promo => promo.CreatedAt).HasColumnType("datetime2");
        });

        modelBuilder.Entity<TenantEnquiry>(entity =>
        {
            entity.ToTable("Enquiries");
            entity.HasKey(enquiry => enquiry.EnquiryId);
            entity.HasIndex(enquiry => enquiry.EnquiryCode).IsUnique();
            entity.Property(enquiry => enquiry.EnquiryCode).HasMaxLength(50).IsRequired();
            entity.Property(enquiry => enquiry.ProductCategory).HasMaxLength(80).IsRequired();
            entity.Property(enquiry => enquiry.Specifications).HasMaxLength(1000).IsRequired();
            entity.Property(enquiry => enquiry.EstimatedCost).HasColumnType("decimal(18,2)");
            entity.Property(enquiry => enquiry.Status).HasMaxLength(30).IsRequired();
            entity.Property(enquiry => enquiry.CreatedAt).HasColumnType("datetime2");
            entity.HasOne<TenantClient>().WithMany().HasForeignKey(enquiry => enquiry.ClientId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TenantPrintOrder>(entity =>
        {
            entity.ToTable("PrintOrders");
            entity.HasKey(order => order.PrintOrderId);
            entity.HasIndex(order => order.TicketNumber).IsUnique();
            entity.Property(order => order.TicketNumber).HasMaxLength(50).IsRequired();
            entity.Property(order => order.ProductCategory).HasMaxLength(80).IsRequired();
            entity.Property(order => order.Specifications).HasMaxLength(1000).IsRequired();
            entity.Property(order => order.ArtworkNotes).HasMaxLength(500).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(30).IsRequired();
            entity.Property(order => order.PaymentStatus).HasMaxLength(20).IsRequired();
            entity.Property(order => order.WidthInches).HasColumnType("decimal(10,2)");
            entity.Property(order => order.HeightInches).HasColumnType("decimal(10,2)");
            entity.Property(order => order.Subtotal).HasColumnType("decimal(18,2)");
            entity.Property(order => order.DiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(order => order.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(order => order.CreatedAt).HasColumnType("datetime2");
            entity.Property(order => order.DueDate).HasColumnType("datetime2");
            entity.HasOne<TenantClient>().WithMany().HasForeignKey(order => order.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TenantMaterial>().WithMany().HasForeignKey(order => order.MaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TenantPaymentTransaction>(entity =>
        {
            entity.ToTable("PaymentTransactions");
            entity.HasKey(payment => payment.PaymentTransactionId);
            entity.HasIndex(payment => payment.InvoiceNumber).IsUnique();
            entity.Property(payment => payment.InvoiceNumber).HasMaxLength(50).IsRequired();
            entity.Property(payment => payment.Subtotal).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.PromoDiscount).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.NetTotal).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.AmountPaid).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.ChangeAmount).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.BalanceRemaining).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(payment => payment.PaidAt).HasColumnType("datetime2");
            entity.HasOne<TenantPrintOrder>().WithMany().HasForeignKey(payment => payment.PrintOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TenantPromo>().WithMany().HasForeignKey(payment => payment.PromoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TenantFeedbackComplaint>(entity =>
        {
            entity.ToTable("FeedbackComplaints");
            entity.HasKey(feedback => feedback.FeedbackId);
            entity.Property(feedback => feedback.TicketNumber).HasMaxLength(50).IsRequired();
            entity.Property(feedback => feedback.Type).HasMaxLength(30).IsRequired();
            entity.Property(feedback => feedback.Subject).HasMaxLength(150).IsRequired();
            entity.Property(feedback => feedback.Message).HasMaxLength(1000).IsRequired();
            entity.Property(feedback => feedback.ResolutionStatus).HasMaxLength(30).IsRequired();
            entity.Property(feedback => feedback.CreatedAt).HasColumnType("datetime2");
            entity.HasOne<TenantClient>().WithMany().HasForeignKey(feedback => feedback.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TenantPrintOrder>().WithMany().HasForeignKey(feedback => feedback.PrintOrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TenantCustomerNotification>(entity =>
        {
            entity.ToTable("CustomerNotifications");
            entity.HasKey(notification => notification.NotificationId);
            entity.Property(notification => notification.ReferenceCode).HasMaxLength(50).IsRequired();
            entity.Property(notification => notification.Channel).HasMaxLength(30).IsRequired();
            entity.Property(notification => notification.Message).HasMaxLength(1000).IsRequired();
            entity.Property(notification => notification.SentAt).HasColumnType("datetime2");
            entity.HasOne<TenantClient>().WithMany().HasForeignKey(notification => notification.ClientId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
