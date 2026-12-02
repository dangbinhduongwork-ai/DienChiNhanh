using DienChiNhanh.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Data;

/// <summary>
/// DbContext EF Core Microsoft SQL Server cho toàn bộ 9 thực thể của Điện Chi Nhánh.
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Meter> Meters => Set<Meter>();
    public DbSet<BillingPeriod> BillingPeriods => Set<BillingPeriod>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();
    public DbSet<TariffVersion> TariffVersions => Set<TariffVersion>();
    public DbSet<TariffTier> TariffTiers => Set<TariffTier>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<MeterReplacement> MeterReplacements => Set<MeterReplacement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(32).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(250).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<Meter>(entity =>
        {
            entity.ToTable("Meters");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SerialNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.SerialNumber).IsUnique();

            entity.HasOne(x => x.Customer)
                .WithMany(c => c.Meters)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BillingPeriod>(entity =>
        {
            entity.ToTable("BillingPeriods");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.Year, x.Month }).IsUnique();
        });

        modelBuilder.Entity<MeterReading>(entity =>
        {
            entity.ToTable("MeterReadings");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.MeterId, x.BillingPeriodId }).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasOne(x => x.Meter)
                .WithMany(m => m.Readings)
                .HasForeignKey(x => x.MeterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.BillingPeriod)
                .WithMany(p => p.Readings)
                .HasForeignKey(x => x.BillingPeriodId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TariffVersion>(entity =>
        {
            entity.ToTable("TariffVersions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceLabel).HasMaxLength(150).IsRequired();
            entity.HasIndex(x => new { x.CustomerType, x.EffectiveFrom }).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<TariffTier>(entity =>
        {
            entity.ToTable("TariffTiers");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TariffVersionId, x.TierOrder }).IsUnique();

            entity.HasOne(x => x.TariffVersion)
                .WithMany(v => v.Tiers)
                .HasForeignKey(x => x.TariffVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.InvoiceNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.CustomerCodeSnapshot).HasMaxLength(32).IsRequired();
            entity.Property(x => x.CustomerNameSnapshot).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CustomerAddressSnapshot).HasMaxLength(250).IsRequired();
            entity.Property(x => x.MeterSerialSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.TariffSourceSnapshot).HasMaxLength(150).IsRequired();

            entity.HasIndex(x => x.InvoiceNumber).IsUnique();
            entity.HasIndex(x => x.MeterReadingId).IsUnique();
            entity.HasIndex(x => new { x.MeterId, x.BillingPeriodId }).IsUnique();

            entity.HasOne(x => x.MeterReading)
                .WithOne(r => r.Invoice)
                .HasForeignKey<Invoice>(x => x.MeterReadingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Meter)
                .WithMany(m => m.Invoices)
                .HasForeignKey(x => x.MeterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.BillingPeriod)
                .WithMany(p => p.Invoices)
                .HasForeignKey(x => x.BillingPeriodId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TariffVersion)
                .WithMany(v => v.Invoices)
                .HasForeignKey(x => x.TariffVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("InvoiceLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TierDescription).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => new { x.InvoiceId, x.TierOrder }).IsUnique();

            entity.HasOne(x => x.Invoice)
                .WithMany(i => i.Lines)
                .HasForeignKey(x => x.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Note).HasMaxLength(250);
            entity.HasIndex(x => x.InvoiceId).IsUnique();

            entity.HasOne(x => x.Invoice)
                .WithOne(i => i.Payment)
                .HasForeignKey<Payment>(x => x.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("AppUsers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Username).HasMaxLength(50).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Username).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ActorFullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ActorRole).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(x => x.EntityKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(400).IsRequired();
            entity.HasIndex(x => x.Timestamp);
        });

        modelBuilder.Entity<MeterReplacement>(entity =>
        {
            entity.ToTable("MeterReplacements");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reason).HasMaxLength(250);
            entity.HasIndex(x => x.NewMeterId).IsUnique();
            entity.HasIndex(x => new { x.CustomerId, x.ReplacedAt });

            entity.HasOne(x => x.Customer)
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.OldMeter)
                .WithMany()
                .HasForeignKey(x => x.OldMeterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.NewMeter)
                .WithMany()
                .HasForeignKey(x => x.NewMeterId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
