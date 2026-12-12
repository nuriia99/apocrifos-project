namespace Apocrifo.Domain;

public sealed record ActionLogEntry(
    string SessionId,
    int Turn,
    string CardId,
    string PlayerAction,
    string Model,
    string Proposal,
    ActionLogVerdict Verdict,
    string? VerdictReason,
    string? ErrorCode,
    int AttemptCount,
    string? RetryReason,
    TimeSpan Latency,
    long InputTokens,
    long OutputTokens,
    decimal CostUsd,
    DateTimeOffset CreatedAt);
