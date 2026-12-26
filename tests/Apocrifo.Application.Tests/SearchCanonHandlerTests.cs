using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.Extensions.Options;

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
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("a"), 0.9)],
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("b"), 0.5)])
        };
        var handler = CreateHandler(embedder, store);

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
        var handler = CreateHandler(
            new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f])),
            store);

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
        var handler = CreateHandler(embedder, store);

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
        var handler = CreateHandler(
            new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f])),
            store);

        var result = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_requires_a_query_and_positive_limit()
    {
        var handler = CreateHandler(
            new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f])),
            new FakeSearchStore());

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
    public async Task HandleAsync_uses_configured_default_limit_and_candidate_count()
    {
        var embedder = new FakeCanonEmbedder(new ReadOnlyMemory<float>([1f, 2f, 3f]));
        var store = new FakeSearchStore
        {
            Candidates = new CanonSearchCandidates(
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("a"), 0.9)],
                [new CanonSearchCandidate(CanonSearchTestData.Chunk("b"), 0.5)])
        };
        var handler = CreateHandler(
            embedder,
            store,
            new CanonSearchOptions { DefaultMaxResults = 1, CandidateCount = 7 });

        var result = await handler.HandleAsync(
            "tachones",
            cancellationToken: TestContext.Current.CancellationToken);

        result.Value.Should().ContainSingle();
        store.CandidateCounts.Should().ContainSingle().Which.Should().Be(7);
    }

    private static SearchCanonHandler CreateHandler(
        FakeCanonEmbedder embedder,
        FakeSearchStore store,
        CanonSearchOptions? options = null)
    {
        return new SearchCanonHandler(
            embedder,
            store,
            Options.Create(options ?? new CanonSearchOptions()));
    }
}
