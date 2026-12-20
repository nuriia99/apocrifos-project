using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class SearchCanonHandler(
    ICanonEmbedder embedder,
    ICanonChunkSearchStore searchStore) : ICanonSearcher
{
    public const int DefaultMaxResults = 5;
    internal const int CandidateCount = 20;

    public Task<OperationResult<IReadOnlyList<CanonSearchHit>>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        return HandleAsync(query, maxResults, cancellationToken);
    }

    public async Task<OperationResult<IReadOnlyList<CanonSearchHit>>> HandleAsync(
        string query,
        int maxResults = DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);

        var embedding = await embedder.EmbedQueryAsync(query, cancellationToken);
        if (embedding.Length != embedder.Dimensions)
        {
            return OperationResult<IReadOnlyList<CanonSearchHit>>.Failure(
                ErrorCodes.InvalidEmbedding,
                $"The query produced {embedding.Length} dimensions; expected {embedder.Dimensions}.");
        }

        var candidates = await searchStore.FindCandidatesAsync(
            embedding,
            query,
            CandidateCount,
            cancellationToken);
        if (candidates.IsFailure)
        {
            return candidates.ToFailure<IReadOnlyList<CanonSearchHit>>();
        }

        var hits = HybridCanonRanker.Rank(query, candidates.Value!, maxResults);
        return OperationResult<IReadOnlyList<CanonSearchHit>>.Success(hits);
    }
}
