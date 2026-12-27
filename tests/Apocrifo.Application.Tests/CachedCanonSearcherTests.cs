using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class CachedCanonSearcherTests
{
    [Fact]
    public async Task SearchAsync_reuses_cached_successful_results()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates(
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("a"), 0.9)],
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("b"), 0.5)])
        };
        using var cache = CreateCache();
        var searcher = CreateSearcher(embedder, store, cache);

        var first = await searcher.SearchAsync(
            "los tachones",
            maxResults: 2,
            cancellationToken: TestContext.Current.CancellationToken);
        var second = await searcher.SearchAsync(
            "los tachones",
            maxResults: 2,
            cancellationToken: TestContext.Current.CancellationToken);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        second.Value!.Select(hit => hit.Chunk.Id).Should().Equal("a", "b");
        embedder.Queries.Should().ContainSingle();
        store.CandidateCounts.Should().ContainSingle();
    }

    [Fact]
    public async Task SearchAsync_caches_separately_for_each_query_and_limit()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates(
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("a"), 0.9)],
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("b"), 0.5)])
        };
        using var cache = CreateCache();
        var searcher = CreateSearcher(embedder, store, cache);

        var limited = await searcher.SearchAsync(
            "los tachones",
            maxResults: 1,
            cancellationToken: TestContext.Current.CancellationToken);
        var wider = await searcher.SearchAsync(
            "los tachones",
            maxResults: 2,
            cancellationToken: TestContext.Current.CancellationToken);
        await searcher.SearchAsync(
            "el canon",
            maxResults: 1,
            cancellationToken: TestContext.Current.CancellationToken);

        limited.Value.Should().ContainSingle();
        wider.Value.Should().HaveCount(2);
        embedder.Queries.Should().HaveCount(3);
        store.CandidateCounts.Should().HaveCount(3);
    }

    [Fact]
    public async Task SearchAsync_does_not_cache_failures()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Failure = OperationResult<CanonSearchCandidates>.Failure(
                "canon_search_failed",
                "db down")
        };
        using var cache = CreateCache();
        var searcher = CreateSearcher(embedder, store, cache);

        var failed = await searcher.SearchAsync(
            "tachones",
            maxResults: 5,
            cancellationToken: TestContext.Current.CancellationToken);
        store.Failure = null;
        store.Candidates = new CanonSearchCandidates(
            [new CanonSearchCandidate(CanonSearchTestData.Chunk("a"), 0.9)],
            []);
        var succeeded = await searcher.SearchAsync(
            "tachones",
            maxResults: 5,
            cancellationToken: TestContext.Current.CancellationToken);

        failed.IsFailure.Should().BeTrue();
        succeeded.IsSuccess.Should().BeTrue();
        embedder.Queries.Should().HaveCount(2);
        store.CandidateCounts.Should().HaveCount(2);
    }

    private static CachedCanonSearcher CreateSearcher(
        FakeCanonEmbedder embedder,
        FakeSearchStore store,
        IMemoryCache cache)
    {
        return new CachedCanonSearcher(
            new SearchCanonHandler(
                embedder,
                store,
                Options.Create(new CanonSearchOptions())),
            new CanonSearchCache(
                cache,
                Options.Create(new CanonSearchCacheOptions()),
                NullLogger<CanonSearchCache>.Instance));
    }

    private static MemoryCache CreateCache()
    {
        return new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = new CanonSearchCacheOptions().SizeLimit
        });
    }
}
