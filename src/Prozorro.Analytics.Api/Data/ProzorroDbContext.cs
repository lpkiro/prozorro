using Microsoft.EntityFrameworkCore;
using Prozorro.Analytics.Api.Domain;

namespace Prozorro.Analytics.Api.Data;

public sealed class ProzorroDbContext(DbContextOptions<ProzorroDbContext> options) : DbContext(options)
{
    public DbSet<Tender> Tenders => Set<Tender>();
    public DbSet<TenderItem> TenderItems => Set<TenderItem>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<TenderSupplier> TenderSuppliers => Set<TenderSupplier>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tender>(entity =>
        {
            entity.ToTable("tenders");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ProzorroId).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.DateCreated);
            entity.HasIndex(x => x.ProcuringEntityName);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ProzorroId).HasColumnName("prozorro_id");
            entity.Property(x => x.DateCreated).HasColumnName("date_created");
            entity.Property(x => x.Status).HasColumnName("status");
            entity.Property(x => x.ProcuringEntityName).HasColumnName("procuring_entity_name");
            entity.Property(x => x.ValueAmount).HasColumnName("value_amount");
            entity.Property(x => x.RawJson).HasColumnName("raw_json");
            entity.Property(x => x.ImportedAt).HasColumnName("imported_at");
            entity.Property(x => x.ProzorroId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ProcuringEntityName).HasMaxLength(512).IsRequired();
            entity.Property(x => x.ValueAmount).HasColumnType("numeric(18,2)");
            entity.Property(x => x.RawJson).HasColumnType("jsonb");
            entity.Property(x => x.ImportedAt).HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<TenderItem>(entity =>
        {
            entity.ToTable("tender_items");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ClassificationId);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.TenderId).HasColumnName("tender_id");
            entity.Property(x => x.ClassificationId).HasColumnName("classification_id");
            entity.Property(x => x.ClassificationId).HasMaxLength(64).IsRequired();
            entity.HasOne(x => x.Tender)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.TenderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Contract>(entity =>
        {
            entity.ToTable("contracts");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.TenderId);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.TenderId).HasColumnName("tender_id");
            entity.Property(x => x.Amount).HasColumnName("amount");
            entity.Property(x => x.Amount).HasColumnType("numeric(18,2)");
            entity.HasOne(x => x.Tender)
                .WithMany(x => x.Contracts)
                .HasForeignKey(x => x.TenderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("suppliers");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name).HasColumnName("name");
            entity.Property(x => x.Name).HasMaxLength(512).IsRequired();
        });

        modelBuilder.Entity<TenderSupplier>(entity =>
        {
            entity.ToTable("tender_suppliers");
            entity.HasKey(x => new { x.TenderId, x.SupplierId });
            entity.Property(x => x.TenderId).HasColumnName("tender_id");
            entity.Property(x => x.SupplierId).HasColumnName("supplier_id");
            entity.HasOne(x => x.Tender)
                .WithMany(x => x.TenderSuppliers)
                .HasForeignKey(x => x.TenderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Supplier)
                .WithMany(x => x.TenderSuppliers)
                .HasForeignKey(x => x.SupplierId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ImportRun>(entity =>
        {
            entity.ToTable("import_runs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.StartedAt).HasColumnName("started_at");
            entity.Property(x => x.FinishedAt).HasColumnName("finished_at");
            entity.Property(x => x.ScannedCount).HasColumnName("scanned_count");
            entity.Property(x => x.MatchedCount).HasColumnName("matched_count");
            entity.Property(x => x.ImportedCount).HasColumnName("imported_count");
            entity.Property(x => x.Error).HasColumnName("error");
            entity.Property(x => x.Error).HasMaxLength(2048);
        });
    }
}
