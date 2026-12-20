using Buklat.Models;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Data;

public class BuklatDbContext : DbContext
{
    public BuklatDbContext(DbContextOptions<BuklatDbContext> options) : base(options)
    {
    }

    public DbSet<ResourceCategory> ResourceCategories => Set<ResourceCategory>();
    public DbSet<ResourceItem> ResourceItems => Set<ResourceItem>();
    public DbSet<LibraryMember> LibraryMembers => Set<LibraryMember>();
    public DbSet<CirculationLog> CirculationLogs => Set<CirculationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ResourceCategory>(entity =>
        {
            entity.HasIndex(c => c.Code).IsUnique();
            entity.Property(c => c.Code).HasMaxLength(16).IsRequired();
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(300);
        });

        modelBuilder.Entity<ResourceItem>(entity =>
        {
            entity.HasIndex(r => r.CallNumber).IsUnique();
            entity.Property(r => r.CallNumber).HasMaxLength(32).IsRequired();
            entity.Property(r => r.Title).HasMaxLength(180).IsRequired();
            entity.Property(r => r.AuthorOrCreator).HasMaxLength(140).IsRequired();
            entity.Property(r => r.ResourceType).HasMaxLength(40).IsRequired();
            entity.Property(r => r.ShelfLocation).HasMaxLength(60).IsRequired();
            entity.Property(r => r.CoverColor).HasMaxLength(16).HasDefaultValue("#2C4A6E");

            entity.HasOne(r => r.Category)
                .WithMany(c => c.ResourceItems)
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LibraryMember>(entity =>
        {
            entity.HasIndex(m => m.MemberCode).IsUnique();
            entity.HasIndex(m => m.Email).IsUnique();
            entity.Property(m => m.MemberCode).HasMaxLength(24).IsRequired();
            entity.Property(m => m.FullName).HasMaxLength(120).IsRequired();
            entity.Property(m => m.Email).HasMaxLength(150).IsRequired();
            entity.Property(m => m.Department).HasMaxLength(100).IsRequired();
            entity.Property(m => m.MemberType).HasMaxLength(30).IsRequired();
            entity.Property(m => m.Status).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<CirculationLog>(entity =>
        {
            entity.HasIndex(l => l.ReferenceNumber).IsUnique();
            entity.Property(l => l.ReferenceNumber).HasMaxLength(32).IsRequired();
            entity.Property(l => l.Status).HasMaxLength(20).IsRequired();

            entity.HasOne(l => l.ResourceItem)
                .WithMany(r => r.CirculationLogs)
                .HasForeignKey(l => l.ResourceItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.LibraryMember)
                .WithMany(m => m.CirculationLogs)
                .HasForeignKey(l => l.LibraryMemberId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
