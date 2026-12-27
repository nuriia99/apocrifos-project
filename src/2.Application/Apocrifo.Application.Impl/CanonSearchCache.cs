using Apocrifo.Application.Contracts;
using Apocrifo.XCutting;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Apocrifo.Application.Impl;

public sealed class CanonSearchCache(
    IMemoryCache cache,
    IOptions<CanonSearchCacheOptions> options,
    ILogger<CanonSearchCache> logger)
{
    private readonly CanonSearchCacheOptions _options = options.Value;

    public async Task<OperationResult<IReadOnlyList<CanonSearchHit>>> GetOrAddAsync(
        string query,
        int maxResults,
        Func<CancellationToken, Task<OperationResult<IReadOnlyList<CanonSearchHit>>>> factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);
        ArgumentNullException.ThrowIfNull(factory);

        var cacheKey = BuildKey(query, maxResults);
        if (cache.TryGetValue<OperationResult<IReadOnlyList<CanonSearchHit>>>(
                cacheKey,
                out var cached)
            && cached is not null)
        {
            logger.LogDebug(
                "Canon search cache hit for query length {QueryLength} and max results {MaxResults}.",
                query.Length,
                maxResults);
            return cached;
        }

        logger.LogDebug(
            "Canon search cache miss for query length {QueryLength} and max results {MaxResults}.",
            query.Length,
            maxResults);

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
            logger.LogDebug(
                "Canon search cache stored {HitCount} hits for query length {QueryLength} and max results {MaxResults}.",
                result.Value?.Count ?? 0,
                query.Length,
                maxResults);
        }

        return result;
    }

    private static string BuildKey(string query, int maxResults)
    {
        return $"canon-search:{maxResults}:{query}";
    }
}
