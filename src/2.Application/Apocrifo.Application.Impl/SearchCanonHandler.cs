using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using Microsoft.Extensions.Options;

namespace Apocrifo.Application.Impl;

public sealed class SearchCanonHandler(
    ICanonQueryEmbedder embedder,
    ICanonChunkSearchStore searchStore,
    IOptions<CanonSearchOptions> options) : ICanonSearcher
{
    private readonly CanonSearchOptions _options = options.Value;

    public Task<OperationResult<IReadOnlyList<CanonSearchHit>>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        return HandleAsync(query, maxResults, cancellationToken);
    }

    public async Task<OperationResult<IReadOnlyList<CanonSearchHit>>> HandleAsync(
        string query,
        int? maxResults = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var resultLimit = maxResults ?? _options.DefaultMaxResults;
        ArgumentOutOfRangeException.ThrowIfLessThan(resultLimit, 1);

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
            _options.CandidateCount,
            cancellationToken);
        if (candidates.IsFailure)
        {
            return candidates.ToFailure<IReadOnlyList<CanonSearchHit>>();
        }

        var hits = HybridCanonRanker.Rank(query, candidates.Value!, resultLimit);
        return OperationResult<IReadOnlyList<CanonSearchHit>>.Success(hits);
    }
}
