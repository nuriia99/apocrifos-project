using Apocrifo.Domain;

namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class ActionLogRecord
{
    public long Id { get; set; }

    public string SessionId { get; set; } = string.Empty;

    public int Turn { get; set; }

    public string CardId { get; set; } = string.Empty;

    public string PlayerAction { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string Proposal { get; set; } = string.Empty;

    public string Verdict { get; set; } = string.Empty;

    public string? VerdictReason { get; set; }

    public string? ErrorCode { get; set; }

    public int AttemptCount { get; set; }

    public string? RetryReason { get; set; }

    public long LatencyMs { get; set; }

    public long InputTokens { get; set; }

    public long OutputTokens { get; set; }

    public decimal CostUsd { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public static ActionLogRecord From(ActionLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return new ActionLogRecord
        {
            SessionId = entry.SessionId,
            Turn = entry.Turn,
            CardId = entry.CardId,
            PlayerAction = entry.PlayerAction,
            Model = entry.Model,
            Proposal = entry.Proposal,
            Verdict = entry.Verdict.ToString(),
            VerdictReason = entry.VerdictReason,
            ErrorCode = entry.ErrorCode,
            AttemptCount = entry.AttemptCount,
            RetryReason = entry.RetryReason,
            LatencyMs = (long)Math.Ceiling(entry.Latency.TotalMilliseconds),
            InputTokens = entry.InputTokens,
            OutputTokens = entry.OutputTokens,
            CostUsd = entry.CostUsd,
            CreatedAt = entry.CreatedAt
        };
    }
}
