using Microsoft.EntityFrameworkCore;

namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<SessionRecord> Sessions => Set<SessionRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var session = modelBuilder.Entity<SessionRecord>();
        session.ToTable("sessions");
        session.HasKey(record => record.Id);
        session.Property(record => record.Id).HasColumnName("id").HasMaxLength(64);
        session.Property(record => record.StateJson).HasColumnName("state").HasColumnType("jsonb").IsRequired();
        session.Property(record => record.UpdatedAt).HasColumnName("updated_at").IsRequired();
        session.Property(record => record.ExpiresAt).HasColumnName("expires_at").IsRequired();
    }
}
