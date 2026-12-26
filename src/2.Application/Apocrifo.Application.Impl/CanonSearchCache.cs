using Apocrifo.Application.Contracts;
using Apocrifo.XCutting;

using Microsoft.Extensions.Caching.Memory;

namespace Apocrifo.Application.Impl;

public sealed class CanonSearchCache(IMemoryCache cache)
{
    internal const int SizeLimit = 256;
    internal static readonly TimeSpan Duration = TimeSpan.FromMinutes(5);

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
                    AbsoluteExpirationRelativeToNow = Duration,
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
