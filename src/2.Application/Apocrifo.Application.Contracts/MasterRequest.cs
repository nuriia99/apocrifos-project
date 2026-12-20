using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record MasterRequest(
    GameState State,
    Card Card,
    string PlayerAction,
    string? Feedback = null,
    IReadOnlyList<CanonExcerpt>? CanonExcerpts = null);
