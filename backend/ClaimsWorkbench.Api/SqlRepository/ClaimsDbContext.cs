using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClaimsWorkbench.Api.SqlRepository;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimFile> Files => Set<ClaimFile>();
    public DbSet<Repairer> Repairers => Set<Repairer>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ClaimEvent> Events => Set<ClaimEvent>();
    public DbSet<ClaimMessage> Messages => Set<ClaimMessage>();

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

        modelBuilder.Entity<ClaimEvent>(e =>
        {
            e.ToTable("claim_events");
            e.HasKey(ev => ev.Id);
            e.HasIndex(ev => new { ev.ClaimId, ev.OccurredAt });
            e.Property(ev => ev.Type).HasConversion<string>();
            e.HasOne<Claim>().WithMany().HasForeignKey(ev => ev.ClaimId);
        });

        modelBuilder.Entity<ClaimMessage>(e =>
        {
            e.ToTable("claim_messages");
            e.HasKey(m => m.Id);
            e.HasIndex(m => new { m.ClaimId, m.SentAt });
            e.Property(m => m.Direction).HasConversion<string>();
            e.HasOne<Claim>().WithMany().HasForeignKey(m => m.ClaimId);
            e.HasOne<Repairer>().WithMany().HasForeignKey(m => m.RepairerId);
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

        // SQLite stores DateTime without a time zone, so values read back as Kind=Unspecified and are
        // serialized without "Z"; browsers then show them as local time. Timestamps are always written
        // as UTC, so mark them UTC on read. IncidentDate is a calendar date, not a moment, so it is left as is.
        var utc = new ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                if (property.ClrType == typeof(DateTime) && property.Name != nameof(Claim.IncidentDate))
                {
                    property.SetValueConverter(utc);
                }
            }
        }
    }
}
