namespace Apocrifo.Presentation.Contracts;

public sealed record FreeActionResponse(
    string Narration,
    bool Accepted,
    string? RejectionReason,
    SessionResponse Session,
    IReadOnlyList<string> Citations);
