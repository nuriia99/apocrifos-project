using Apocrifo.Application.Contracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class CachedCanonSearcher(
    ICanonSearcher inner,
    CanonSearchCache cache) : ICanonSearcher
{
    public Task<OperationResult<IReadOnlyList<CanonSearchHit>>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        return cache.GetOrAddAsync(
            query,
            maxResults,
            token => inner.SearchAsync(query, maxResults, token),
            cancellationToken);
    }
}
