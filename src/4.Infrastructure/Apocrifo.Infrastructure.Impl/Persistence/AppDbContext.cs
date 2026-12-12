using Microsoft.EntityFrameworkCore;

namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<SessionRecord> Sessions => Set<SessionRecord>();

    public DbSet<ActionLogRecord> ActionLogs => Set<ActionLogRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var session = modelBuilder.Entity<SessionRecord>();
        session.ToTable("sessions");
        session.HasKey(record => record.Id);
        session.Property(record => record.Id).HasColumnName("id").HasMaxLength(64);
        session.Property(record => record.StateJson).HasColumnName("state").HasColumnType("jsonb").IsRequired();
        session.Property(record => record.UpdatedAt).HasColumnName("updated_at").IsRequired();
        session.Property(record => record.ExpiresAt).HasColumnName("expires_at").IsRequired();

        var actionLog = modelBuilder.Entity<ActionLogRecord>();
        actionLog.ToTable("action_log");
        actionLog.HasKey(record => record.Id);
        actionLog.Property(record => record.Id).HasColumnName("id");
        actionLog.Property(record => record.SessionId).HasColumnName("session_id").HasMaxLength(64).IsRequired();
        actionLog.Property(record => record.Turn).HasColumnName("turn").IsRequired();
        actionLog.Property(record => record.CardId).HasColumnName("card_id").HasMaxLength(64).IsRequired();
        actionLog.Property(record => record.PlayerAction).HasColumnName("player_action").HasColumnType("text").IsRequired();
        actionLog.Property(record => record.Model).HasColumnName("model").HasMaxLength(128).IsRequired();
        actionLog.Property(record => record.Proposal).HasColumnName("proposal").HasColumnType("text").IsRequired();
        actionLog.Property(record => record.Verdict).HasColumnName("verdict").HasMaxLength(32).IsRequired();
        actionLog.Property(record => record.VerdictReason).HasColumnName("verdict_reason").HasColumnType("text");
        actionLog.Property(record => record.ErrorCode).HasColumnName("error_code").HasMaxLength(64);
        actionLog.Property(record => record.AttemptCount).HasColumnName("attempt_count").IsRequired();
        actionLog.Property(record => record.RetryReason).HasColumnName("retry_reason").HasColumnType("text");
        actionLog.Property(record => record.LatencyMs).HasColumnName("latency_ms").IsRequired();
        actionLog.Property(record => record.InputTokens).HasColumnName("input_tokens").IsRequired();
        actionLog.Property(record => record.OutputTokens).HasColumnName("output_tokens").IsRequired();
        actionLog.Property(record => record.CostUsd).HasColumnName("cost_usd").HasPrecision(18, 6).IsRequired();
        actionLog.Property(record => record.CreatedAt).HasColumnName("created_at").IsRequired();
        actionLog.HasIndex(record => record.SessionId).HasDatabaseName("ix_action_log_session_id");
        actionLog.HasIndex(record => record.CreatedAt).HasDatabaseName("ix_action_log_created_at");
    }
}
