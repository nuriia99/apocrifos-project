namespace Apocrifo.Application.Contracts;

public sealed record CanonSearchCandidates(
    IReadOnlyList<CanonSearchCandidate> Vector,
    IReadOnlyList<CanonSearchCandidate> Lexical);
