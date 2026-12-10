using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.SqlRepository;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimFile> Files => Set<ClaimFile>();
    public DbSet<Repairer> Repairers => Set<Repairer>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claim>(e =>
        {
            e.ToTable("claims");
            e.HasKey(c => c.Id);
            e.HasIndex(c => c.ClaimNumber).IsUnique();
            e.HasIndex(c => c.AssignedAdjusterId);
            e.Property(c => c.Type).HasConversion<string>();
            e.Property(c => c.Status).HasConversion<string>();
            e.Property(c => c.Priority).HasConversion<string>();
            e.HasOne<User>().WithMany().HasForeignKey(c => c.AssignedAdjusterId);
            e.HasOne<Repairer>().WithMany().HasForeignKey(c => c.RepairerId);
        });

        modelBuilder.Entity<ClaimFile>(e =>
        {
            e.ToTable("files");
            e.HasKey(f => f.Id);
            e.HasOne<Claim>().WithMany().HasForeignKey(f => f.ClaimId);
            e.HasOne<User>().WithMany().HasForeignKey(f => f.UploadedBy);
        });

        modelBuilder.Entity<Repairer>(e =>
        {
            e.ToTable("repairers");
            e.HasKey(r => r.Id);
            e.Property(r => r.Type).HasConversion<string>();
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Username).IsUnique();
        });
    }
}
