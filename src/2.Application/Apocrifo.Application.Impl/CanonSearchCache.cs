using Apocrifo.Application.Contracts;
using Apocrifo.XCutting;

using Microsoft.Extensions.Caching.Memory;

using Microsoft.Extensions.Options;

namespace Apocrifo.Application.Impl;

public sealed class CanonSearchCache(
    IMemoryCache cache,
    IOptions<CanonSearchCacheOptions> options)
{
    private readonly CanonSearchCacheOptions _options = options.Value;

    public async Task<OperationResult<IReadOnlyList<CanonSearchHit>>> GetOrAddAsync(
        string query,
        int maxResults,
        Func<CancellationToken, Task<OperationResult<IReadOnlyList<CanonSearchHit>>>> factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);

        var cacheKey = BuildKey(query, maxResults);
        if (cache.TryGetValue<OperationResult<IReadOnlyList<CanonSearchHit>>>(
                cacheKey,
                out var cached)
            && cached is not null)
        {
            return cached;
        }

        var result = await factory(cancellationToken);
        if (result.IsSuccess)
        {
            cache.Set(
                cacheKey,
                result,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = _options.Duration,
                    Size = 1
                });
        }

        return result;
    }

    private static string BuildKey(string query, int maxResults)
    {
        return $"canon-search:{maxResults}:{query}";
    }
}
