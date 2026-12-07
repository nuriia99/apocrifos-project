using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record MasterResponse(
    string Narration,
    bool Accepted,
    string? RejectionReason,
    IReadOnlyList<StateChange> StateChanges,
    IReadOnlyList<string> Citations);
