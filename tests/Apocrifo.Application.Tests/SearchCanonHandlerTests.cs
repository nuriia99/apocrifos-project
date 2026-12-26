using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.Extensions.Caching.Memory;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class SearchCanonHandlerTests
{
    [Fact]
    public async Task HandleAsync_embeds_the_query_and_ranks_candidates()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates(
                [new CanonSearchCandidate(Chunk("a"), 0.9)],
                [new CanonSearchCandidate(Chunk("b"), 0.5)])
        };
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(embedder, store, cache);

        var result = await handler.HandleAsync(
            "los tachones",
            maxResults: 2,
            cancellationToken: TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Select(hit => hit.Chunk.Id).Should().Equal("a", "b");
        embedder.Queries.Should().ContainSingle().Which.Should().Be("los tachones");
        store.QueryEmbeddings.Should().ContainSingle()
            .Which.ToArray().Should().Equal(1f, 2f, 3f);
        store.Queries.Should().ContainSingle().Which.Should().Be("los tachones");
        store.CandidateCounts.Should().ContainSingle().Which.Should().Be(20);
    }

    [Fact]
    public async Task HandleAsync_propagates_a_store_failure()
    {
        var store = new FakeSearchStore
        {
            Failure = OperationResult<CanonSearchCandidates>.Failure(
                "canon_search_failed",
                "db down")
        };
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(
            new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f])),
            store,
            cache);

        var result = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("canon_search_failed");
    }

    [Fact]
    public async Task HandleAsync_rejects_wrong_embedding_dimensions()
    {
        var store = new FakeSearchStore();
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f]), dimensions: 3);
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(embedder, store, cache);

        var result = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("invalid_embedding");
        store.CandidateCounts.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_returns_empty_hits_when_there_are_no_candidates()
    {
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates([], [])
        };
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(
            new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f])),
            store,
            cache);

        var result = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_requires_a_query_and_positive_limit()
    {
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(
            new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f])),
            new FakeSearchStore(),
            cache);

        var emptyAction = () => handler.HandleAsync(
            " ",
            cancellationToken: TestContext.Current.CancellationToken);
        var limitAction = () => handler.HandleAsync(
            "tachones",
            maxResults: 0,
            cancellationToken: TestContext.Current.CancellationToken);

        await emptyAction.Should().ThrowAsync<ArgumentException>();
        await limitAction.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task HandleAsync_reuses_cached_successful_results()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates(
                [new CanonSearchCandidate(Chunk("a"), 0.9)],
                [new CanonSearchCandidate(Chunk("b"), 0.5)])
        };
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(embedder, store, cache);

        var first = await handler.HandleAsync(
            "los tachones",
            maxResults: 2,
            cancellationToken: TestContext.Current.CancellationToken);
        var second = await handler.HandleAsync(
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
    public async Task HandleAsync_caches_separately_for_each_query_and_limit()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates(
                [new CanonSearchCandidate(Chunk("a"), 0.9)],
                [new CanonSearchCandidate(Chunk("b"), 0.5)])
        };
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(embedder, store, cache);

        var limited = await handler.HandleAsync(
            "los tachones",
            maxResults: 1,
            cancellationToken: TestContext.Current.CancellationToken);
        var wider = await handler.HandleAsync(
            "los tachones",
            maxResults: 2,
            cancellationToken: TestContext.Current.CancellationToken);
        await handler.HandleAsync(
            "el canon",
            maxResults: 1,
            cancellationToken: TestContext.Current.CancellationToken);

        limited.Value.Should().ContainSingle();
        wider.Value.Should().HaveCount(2);
        embedder.Queries.Should().HaveCount(3);
        store.CandidateCounts.Should().HaveCount(3);
    }

    [Fact]
    public async Task HandleAsync_does_not_cache_failures()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Failure = OperationResult<CanonSearchCandidates>.Failure(
                "canon_search_failed",
                "db down")
        };
        using var cache = CreateCache();
        var handler = new SearchCanonHandler(embedder, store, cache);

        var failed = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);
        store.Failure = null;
        store.Candidates = new CanonSearchCandidates(
            [new CanonSearchCandidate(Chunk("a"), 0.9)],
            []);
        var succeeded = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);

        failed.IsFailure.Should().BeTrue();
        succeeded.IsSuccess.Should().BeTrue();
        embedder.Queries.Should().HaveCount(2);
        store.CandidateCounts.Should().HaveCount(2);
    }

    private static MemoryCache CreateCache()
    {
        return new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = SearchCanonHandler.CacheSizeLimit
        });
    }

    private static CanonChunk Chunk(string id)
    {
        return new CanonChunk(id, "fuente", "Encabezado", "Contenido");
    }

    private sealed class FakeCanonEmbedder(ReadOnlyMemory<float> queryEmbedding, int dimensions = 3)
        : ICanonEmbedder
    {
        public int Dimensions { get; } = dimensions;

        public List<string> Queries { get; } = [];

        public Task<ReadOnlyMemory<float>> EmbedDocumentAsync(
            string heading,
            string content,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<ReadOnlyMemory<float>> EmbedQueryAsync(
            string query,
            CancellationToken cancellationToken = default)
        {
            Queries.Add(query);
            return Task.FromResult(queryEmbedding);
        }
    }

    private sealed class FakeSearchStore : ICanonChunkSearchStore
    {
        public CanonSearchCandidates Candidates { get; set; } =
            new CanonSearchCandidates([], []);

        public OperationResult<CanonSearchCandidates>? Failure { get; set; }

        public List<ReadOnlyMemory<float>> QueryEmbeddings { get; } = [];

        public List<string> Queries { get; } = [];

        public List<int> CandidateCounts { get; } = [];

        public Task<OperationResult<CanonSearchCandidates>> FindCandidatesAsync(
            ReadOnlyMemory<float> queryEmbedding,
            string query,
            int candidateCount,
            CancellationToken cancellationToken = default)
        {
            QueryEmbeddings.Add(queryEmbedding);
            Queries.Add(query);
            CandidateCounts.Add(candidateCount);
            return Task.FromResult(Failure ?? OperationResult<CanonSearchCandidates>.Success(Candidates));
        }
    }
}
