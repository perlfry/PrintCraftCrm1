using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintCraft.domain.entities;

namespace PrintCraft.infrastructure.data;

public class MasterCrmDbContext : IdentityDbContext
{
    public MasterCrmDbContext(DbContextOptions<MasterCrmDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyDatabase> CompanyDatabases => Set<CompanyDatabase>();
    public DbSet<Device> Devices { get; set; } = null!;
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<ClientTier> ClientTiers => Set<ClientTier>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ServiceCatalog> ServiceCatalogs => Set<ServiceCatalog>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<MaterialInventory> MaterialInventories => Set<MaterialInventory>();
    public DbSet<Promo> Promos => Set<Promo>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<PrintEquipment> PrintEquipments => Set<PrintEquipment>();
    public DbSet<PrintOrder> PrintOrders => Set<PrintOrder>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<FeedbackComplaint> FeedbackComplaints => Set<FeedbackComplaint>();
    public DbSet<CustomerNotification> CustomerNotifications => Set<CustomerNotification>();
    public DbSet<SubscriptionAndPolicy> SubscriptionsAndPolicies => Set<SubscriptionAndPolicy>();
    public DbSet<AuditAndSyncLog> AuditAndSyncLogs => Set<AuditAndSyncLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Company>(entity =>
        {
            entity.HasKey(company => company.CompanyId);
            entity.Property(company => company.CompanyCode)
                .IsRequired()
                .HasMaxLength(50);
            entity.HasIndex(company => company.CompanyCode)
                .IsUnique();
            entity.Property(company => company.CompanyName)
                .IsRequired()
                .HasMaxLength(200);
        });

        builder.Entity<CompanyDatabase>(entity =>
        {
            entity.HasKey(companyDatabase => companyDatabase.CompanyDatabaseId);
            entity.Property(companyDatabase => companyDatabase.ServerName)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(companyDatabase => companyDatabase.DatabaseName)
                .IsRequired()
                .HasMaxLength(200);
            entity.HasOne(companyDatabase => companyDatabase.Company)
                .WithMany()
                .HasForeignKey(companyDatabase => companyDatabase.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Device>(entity =>
        {
            entity.HasKey(device => device.DeviceId);
            entity.Property(device => device.DeviceCode)
                .IsRequired()
                .HasMaxLength(50);
            entity.Property(device => device.DeviceName)
                .IsRequired()
                .HasMaxLength(200);
            entity.HasOne(device => device.Company)
                .WithMany(company => company.Devices)
                .HasForeignKey(device => device.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(device => new { device.CompanyId, device.DeviceCode })
                .IsUnique();
        });

        static void ConfigureSync<TEntity>(EntityTypeBuilder<TEntity> entity) where TEntity : class
        {
            entity.HasIndex("SyncId")
                .IsUnique();
            entity.HasOne<Company>()
                .WithMany()
                .HasForeignKey("CompanyId")
                .OnDelete(DeleteBehavior.Restrict);
        }

        builder.Entity<Branch>(entity =>
        {
            entity.HasKey(branch => branch.BranchId);
            ConfigureSync(entity);
        });

        builder.Entity<StaffUser>(entity =>
        {
            entity.HasKey(staffUser => staffUser.StaffUserId);
            ConfigureSync(entity);
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(staffUser => staffUser.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ClientTier>(entity =>
        {
            entity.HasKey(clientTier => clientTier.ClientTierId);
            ConfigureSync(entity);
            entity.Property(clientTier => clientTier.DiscountPercent).HasColumnType("decimal(18,2)");
            entity.Property(clientTier => clientTier.MaxCreditLimit).HasColumnType("decimal(18,2)");
        });

        builder.Entity<Client>(entity =>
        {
            entity.HasKey(client => client.ClientId);
            ConfigureSync(entity);
            entity.HasOne<ClientTier>()
                .WithMany()
                .HasForeignKey(client => client.ClientTierId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ServiceCatalog>(entity =>
        {
            entity.HasKey(serviceCatalog => serviceCatalog.ServiceCatalogId);
            ConfigureSync(entity);
            entity.Property(serviceCatalog => serviceCatalog.BaseUnitPrice).HasColumnType("decimal(18,2)");
        });

        builder.Entity<Supplier>(entity =>
        {
            entity.HasKey(supplier => supplier.SupplierId);
            ConfigureSync(entity);
        });

        builder.Entity<MaterialInventory>(entity =>
        {
            entity.HasKey(materialInventory => materialInventory.MaterialInventoryId);
            ConfigureSync(entity);
            entity.Property(materialInventory => materialInventory.StockQty).HasColumnType("decimal(18,2)");
            entity.Property(materialInventory => materialInventory.ReorderLevel).HasColumnType("decimal(18,2)");
            entity.Property(materialInventory => materialInventory.UnitCost).HasColumnType("decimal(18,2)");
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(materialInventory => materialInventory.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>()
                .WithMany()
                .HasForeignKey(materialInventory => materialInventory.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Promo>(entity =>
        {
            entity.HasKey(promo => promo.PromoId);
            ConfigureSync(entity);
            entity.Property(promo => promo.DiscountValue).HasColumnType("decimal(18,2)");
        });

        builder.Entity<Enquiry>(entity =>
        {
            entity.HasKey(enquiry => enquiry.EnquiryId);
            ConfigureSync(entity);
            entity.Property(enquiry => enquiry.EstimatedCost).HasColumnType("decimal(18,2)");
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(enquiry => enquiry.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>()
                .WithMany()
                .HasForeignKey(enquiry => enquiry.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>()
                .WithMany()
                .HasForeignKey(enquiry => enquiry.CreatedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PrintEquipment>(entity =>
        {
            entity.HasKey(printEquipment => printEquipment.PrintEquipmentId);
            ConfigureSync(entity);
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(printEquipment => printEquipment.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PrintOrder>(entity =>
        {
            entity.HasKey(printOrder => printOrder.PrintOrderId);
            ConfigureSync(entity);
            entity.HasIndex(printOrder => printOrder.TicketNumber)
                .IsUnique();
            entity.Property(printOrder => printOrder.Subtotal).HasColumnType("decimal(18,2)");
            entity.Property(printOrder => printOrder.DiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(printOrder => printOrder.TotalAmount).HasColumnType("decimal(18,2)");
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(printOrder => printOrder.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>()
                .WithMany()
                .HasForeignKey(printOrder => printOrder.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ServiceCatalog>()
                .WithMany()
                .HasForeignKey(printOrder => printOrder.ServiceCatalogId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Promo>()
                .WithMany()
                .HasForeignKey(printOrder => printOrder.PromoId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>()
                .WithMany()
                .HasForeignKey(printOrder => printOrder.AssignedStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PrintEquipment>()
                .WithMany()
                .HasForeignKey(printOrder => printOrder.PrintEquipmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasKey(paymentTransaction => paymentTransaction.PaymentTransactionId);
            ConfigureSync(entity);
            entity.Property(paymentTransaction => paymentTransaction.Amount).HasColumnType("decimal(18,2)");
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(paymentTransaction => paymentTransaction.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PrintOrder>()
                .WithMany()
                .HasForeignKey(paymentTransaction => paymentTransaction.PrintOrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>()
                .WithMany()
                .HasForeignKey(paymentTransaction => paymentTransaction.ProcessedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>()
                .WithMany()
                .HasForeignKey(paymentTransaction => paymentTransaction.ApprovedByManagerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FeedbackComplaint>(entity =>
        {
            entity.HasKey(feedbackComplaint => feedbackComplaint.FeedbackComplaintId);
            ConfigureSync(entity);
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(feedbackComplaint => feedbackComplaint.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>()
                .WithMany()
                .HasForeignKey(feedbackComplaint => feedbackComplaint.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PrintOrder>()
                .WithMany()
                .HasForeignKey(feedbackComplaint => feedbackComplaint.PrintOrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>()
                .WithMany()
                .HasForeignKey(feedbackComplaint => feedbackComplaint.LoggedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CustomerNotification>(entity =>
        {
            entity.HasKey(customerNotification => customerNotification.CustomerNotificationId);
            ConfigureSync(entity);
            entity.HasOne<PrintOrder>()
                .WithMany()
                .HasForeignKey(customerNotification => customerNotification.PrintOrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Client>()
                .WithMany()
                .HasForeignKey(customerNotification => customerNotification.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SubscriptionAndPolicy>(entity =>
        {
            entity.HasKey(subscriptionAndPolicy => subscriptionAndPolicy.SubscriptionAndPolicyId);
            ConfigureSync(entity);
        });

        builder.Entity<AuditAndSyncLog>(entity =>
        {
            entity.HasKey(auditAndSyncLog => auditAndSyncLog.AuditAndSyncLogId);
            ConfigureSync(entity);
            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(auditAndSyncLog => auditAndSyncLog.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StaffUser>()
                .WithMany()
                .HasForeignKey(auditAndSyncLog => auditAndSyncLog.StaffUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
