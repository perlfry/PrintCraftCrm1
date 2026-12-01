using Microsoft.EntityFrameworkCore;
using PrintCraft.domain.entities;

namespace PrintCraft.infrastructure.data;

public class MasterCrmDbContext : DbContext
{
    public MasterCrmDbContext(DbContextOptions<MasterCrmDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<CompanyDatabase> CompanyDatabases => Set<CompanyDatabase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("Companies");
            entity.HasKey(company => company.CompanyId);
            entity.Property(company => company.CompanyCode).HasMaxLength(50).IsRequired();
            entity.HasIndex(company => company.CompanyCode).IsUnique();
            entity.Property(company => company.CompanyName).HasMaxLength(150).IsRequired();
            entity.Property(company => company.CreatedAt).HasColumnType("datetime2");
        });

        modelBuilder.Entity<Device>(entity =>
        {
            entity.ToTable("Devices");
            entity.HasKey(device => device.DeviceId);
            entity.Property(device => device.DeviceCode).HasMaxLength(50).IsRequired();
            entity.HasIndex(device => device.DeviceCode).IsUnique();
            entity.Property(device => device.DeviceName).HasMaxLength(100).IsRequired();
            entity.Property(device => device.CreatedAt).HasColumnType("datetime2");
            entity.HasOne(device => device.Company).WithMany(company => company.Devices)
                .HasForeignKey(device => device.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompanyDatabase>(entity =>
        {
            entity.ToTable("CompanyDatabases");
            entity.HasKey(database => database.CompanyDatabaseId);
            entity.Property(database => database.ServerName).HasMaxLength(150).IsRequired();
            entity.Property(database => database.DatabaseName).HasMaxLength(100).IsRequired();
            entity.Property(database => database.CredentialKey).HasMaxLength(50).IsRequired();
            entity.HasOne(database => database.Company).WithMany()
                .HasForeignKey(database => database.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
