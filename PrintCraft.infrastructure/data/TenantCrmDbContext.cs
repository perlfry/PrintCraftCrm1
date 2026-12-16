using Microsoft.EntityFrameworkCore;
using PrintCraft.domain.entities;

namespace PrintCraft.infrastructure.data;

public class TenantCrmDbContext : DbContext
{
    public TenantCrmDbContext(DbContextOptions<TenantCrmDbContext> options) : base(options)
    {
    }

    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ClientTier> ClientTiers => Set<ClientTier>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<MaterialInventory> Materials => Set<MaterialInventory>();
    public DbSet<Promo> Promos => Set<Promo>();
    public DbSet<ServiceCatalog> ServiceCatalog => Set<ServiceCatalog>();
    public DbSet<PrintEquipment> PrintEquipment => Set<PrintEquipment>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<PrintOrder> PrintOrders => Set<PrintOrder>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<FeedbackComplaint> FeedbackComplaints => Set<FeedbackComplaint>();
    public DbSet<CustomerNotification> CustomerNotifications => Set<CustomerNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureSyncEntity<StaffUser>(modelBuilder, "StaffUsers", user => user.StaffUserId);
        ConfigureSyncEntity<Client>(modelBuilder, "Clients", client => client.ClientId);
        ConfigureSyncEntity<ClientTier>(modelBuilder, "ClientTiers", tier => tier.ClientTierId);
        ConfigureSyncEntity<Branch>(modelBuilder, "Branches", branch => branch.BranchId);
        ConfigureSyncEntity<Supplier>(modelBuilder, "Suppliers", supplier => supplier.SupplierId);
        ConfigureSyncEntity<MaterialInventory>(modelBuilder, "Materials", material => material.MaterialInventoryId);
        ConfigureSyncEntity<Promo>(modelBuilder, "Promos", promo => promo.PromoId);
        ConfigureSyncEntity<ServiceCatalog>(modelBuilder, "ServiceCatalog", service => service.ServiceCatalogId);
        ConfigureSyncEntity<PrintEquipment>(modelBuilder, "PrintEquipment", equipment => equipment.PrintEquipmentId);
        ConfigureSyncEntity<Enquiry>(modelBuilder, "Enquiries", enquiry => enquiry.EnquiryId);
        ConfigureSyncEntity<PrintOrder>(modelBuilder, "PrintOrders", order => order.PrintOrderId);
        ConfigureSyncEntity<PaymentTransaction>(modelBuilder, "PaymentTransactions", payment => payment.PaymentTransactionId);
        ConfigureSyncEntity<FeedbackComplaint>(modelBuilder, "FeedbackComplaints", feedback => feedback.FeedbackComplaintId);
        ConfigureSyncEntity<CustomerNotification>(modelBuilder, "CustomerNotifications", notification => notification.CustomerNotificationId);

        modelBuilder.Entity<StaffUser>(entity =>
        {
            entity.Property(user => user.FullName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Username).HasMaxLength(80).IsRequired();
            entity.HasIndex(user => user.Username).IsUnique();
            entity.Property(user => user.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(user => user.Role).HasMaxLength(30).IsRequired();
            entity.HasOne<Branch>().WithMany().HasForeignKey(user => user.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Client>(entity =>
        {
            entity.Property(client => client.FullName).HasMaxLength(120).IsRequired();
            entity.Property(client => client.CompanyName).HasMaxLength(150).IsRequired();
            entity.Property(client => client.Phone).HasMaxLength(50).IsRequired();
            entity.Property(client => client.Email).HasMaxLength(150).IsRequired();
            entity.HasOne<ClientTier>().WithMany().HasForeignKey(client => client.ClientTierId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClientTier>(entity =>
        {
            entity.Property(tier => tier.TierName).HasMaxLength(50).IsRequired();
            entity.Property(tier => tier.DiscountPercent).HasColumnType("decimal(5,2)");
            entity.Property(tier => tier.MaxCreditLimit).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.Property(branch => branch.BranchCode).HasMaxLength(50).IsRequired();
            entity.HasIndex(branch => new { branch.CompanyId, branch.BranchCode }).IsUnique();
            entity.Property(branch => branch.BranchName).HasMaxLength(100).IsRequired();
            entity.Property(branch => branch.Address).HasMaxLength(300).IsRequired();
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.Property(supplier => supplier.SupplierName).HasMaxLength(120).IsRequired();
            entity.Property(supplier => supplier.ContactInfo).HasMaxLength(300).IsRequired();
        });

        modelBuilder.Entity<MaterialInventory>(entity =>
        {
            entity.Property(material => material.MaterialInventoryId).HasColumnName("MaterialId");
            entity.Property(material => material.ItemName).HasMaxLength(120).IsRequired();
            entity.Property(material => material.Unit).HasMaxLength(30).IsRequired();
            entity.Property(material => material.StockQty).HasColumnType("decimal(18,2)");
            entity.Property(material => material.ReorderLevel).HasColumnType("decimal(18,2)");
            entity.Property(material => material.UnitCost).HasColumnType("decimal(18,2)");
            entity.HasOne<Branch>().WithMany().HasForeignKey(material => material.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>().WithMany().HasForeignKey(material => material.SupplierId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Promo>(entity =>
        {
            entity.Property(promo => promo.PromoCode).HasMaxLength(50).IsRequired();
            entity.HasIndex(promo => new { promo.CompanyId, promo.PromoCode }).IsUnique();
            entity.Property(promo => promo.DiscountType).HasMaxLength(20).IsRequired();
            entity.Property(promo => promo.DiscountValue).HasColumnType("decimal(12,2)");
            entity.Property(promo => promo.ValidUntil).HasColumnType("datetime2");
        });

        modelBuilder.Entity<ServiceCatalog>(entity =>
        {
            entity.Property(service => service.ServiceName).HasMaxLength(120).IsRequired();
            entity.Property(service => service.ProductCategory).HasMaxLength(80).IsRequired();
            entity.Property(service => service.PricingUnit).HasMaxLength(30).IsRequired();
            entity.Property(service => service.BaseUnitPrice).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<PrintEquipment>(entity =>
        {
            entity.Property(equipment => equipment.MachineName).HasMaxLength(100).IsRequired();
            entity.Property(equipment => equipment.MachineType).HasMaxLength(80).IsRequired();
            entity.Property(equipment => equipment.Status).HasMaxLength(30).IsRequired();
            entity.Property(equipment => equipment.DowntimeNote).HasMaxLength(1000);
            entity.HasOne<Branch>().WithMany().HasForeignKey(equipment => equipment.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Enquiry>(entity =>
        {
            entity.Property(enquiry => enquiry.SpecificationsJson).HasMaxLength(4000).IsRequired();
            entity.Property(enquiry => enquiry.EstimatedCost).HasColumnType("decimal(18,2)");
            entity.Property(enquiry => enquiry.Status).HasMaxLength(30).IsRequired();
            entity.Property(enquiry => enquiry.FollowUpDate).HasColumnType("datetime2");
            entity.HasOne<Branch>().WithMany().HasForeignKey(enquiry => enquiry.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>().WithMany().HasForeignKey(enquiry => enquiry.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>().WithMany().HasForeignKey(enquiry => enquiry.CreatedByStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PrintOrder>(entity =>
        {
            entity.Property(order => order.TicketNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(order => new { order.CompanyId, order.TicketNumber }).IsUnique();
            entity.Property(order => order.MaterialType).HasMaxLength(80).IsRequired();
            entity.Property(order => order.WidthInches).HasColumnType("float");
            entity.Property(order => order.HeightInches).HasColumnType("float");
            entity.Property(order => order.ArtworkFilePath).HasMaxLength(1000).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(40).IsRequired();
            entity.Property(order => order.FileIssueNote).HasMaxLength(1000);
            entity.Property(order => order.Subtotal).HasColumnType("decimal(18,2)");
            entity.Property(order => order.DiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(order => order.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(order => order.DueDate).HasColumnType("datetime2");
            entity.HasOne<Branch>().WithMany().HasForeignKey(order => order.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>().WithMany().HasForeignKey(order => order.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ServiceCatalog>().WithMany().HasForeignKey(order => order.ServiceCatalogId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Promo>().WithMany().HasForeignKey(order => order.PromoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>().WithMany().HasForeignKey(order => order.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PrintEquipment>().WithMany().HasForeignKey(order => order.PrintEquipmentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.Property(payment => payment.Amount).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(payment => payment.TransactionType).HasMaxLength(30).IsRequired();
            entity.HasOne<Branch>().WithMany().HasForeignKey(payment => payment.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PrintOrder>().WithMany().HasForeignKey(payment => payment.PrintOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>().WithMany().HasForeignKey(payment => payment.ProcessedByStaffId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>().WithMany().HasForeignKey(payment => payment.ApprovedByManagerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FeedbackComplaint>(entity =>
        {
            entity.Property(feedback => feedback.FeedbackComplaintId).HasColumnName("FeedbackId");
            entity.Property(feedback => feedback.Type).HasMaxLength(30).IsRequired();
            entity.Property(feedback => feedback.Message).HasMaxLength(1000).IsRequired();
            entity.Property(feedback => feedback.ResolutionStatus).HasMaxLength(30).IsRequired();
            entity.HasOne<Branch>().WithMany().HasForeignKey(feedback => feedback.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>().WithMany().HasForeignKey(feedback => feedback.ClientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PrintOrder>().WithMany().HasForeignKey(feedback => feedback.PrintOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>().WithMany().HasForeignKey(feedback => feedback.LoggedByStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerNotification>(entity =>
        {
            entity.Property(notification => notification.CustomerNotificationId).HasColumnName("NotificationId");
            entity.Property(notification => notification.Channel).HasMaxLength(30).IsRequired();
            entity.Property(notification => notification.Message).HasMaxLength(1000).IsRequired();
            entity.Property(notification => notification.DeliveryStatus).HasMaxLength(30).IsRequired();
            entity.HasOne<PrintOrder>().WithMany().HasForeignKey(notification => notification.PrintOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>().WithMany().HasForeignKey(notification => notification.ClientId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureSyncEntity<TEntity>(ModelBuilder modelBuilder, string tableName, System.Linq.Expressions.Expression<Func<TEntity, object?>> keySelector)
        where TEntity : class
    {
        modelBuilder.Entity<TEntity>(entity =>
        {
            entity.ToTable(tableName, table => table.UseSqlOutputClause(false));
            entity.HasKey(keySelector);
            entity.Property<Guid>("SyncId").IsRequired();
            entity.HasIndex("SyncId").IsUnique();
            entity.Property<int>("CompanyId").IsRequired();
            entity.HasIndex("CompanyId");
            entity.Property<DateTime>("CreatedAt").HasColumnType("datetime2");
            entity.Property<DateTime>("UpdatedAt").HasColumnType("datetime2");
            entity.Property<bool>("IsSynced").IsRequired();
            entity.Property<bool>("IsDeleted").IsRequired();
        });
    }
}
