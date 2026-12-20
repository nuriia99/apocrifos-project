using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.XCutting;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class IngestCanonHandlerTests
{
    [Fact]
    public async Task HandleAsync_embeds_chunks_and_replaces_the_store()
    {
        var source = new FakeCanonSource([
            new CanonDocument(
                "vespera",
                "# Véspera\n\n## Los tachones\n\nUn tachón borra una parte del mundo.")
        ]);
        var embedder = new FakeCanonEmbedder(text => [text.Length, 1, 2]);
        var store = new FakeCanonChunkStore();
        var handler = new IngestCanonHandler(source, embedder, store);

        var result = await handler.HandleAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new CanonIngestResult(1, 1));
        store.Calls.Should().Be(1);
        store.Chunks.Should().ContainSingle();
        var stored = store.Chunks[0];
        stored.Chunk.Id.Should().Be("vespera#los-tachones");
        stored.Chunk.Citation.Should().Be("canon:vespera#los-tachones");
        stored.Embedding.ToArray().Should().Equal(
            "Los tachones\nUn tachón borra una parte del mundo.".Length, 1, 2);
        embedder.Inputs.Should().ContainSingle()
            .Which.Should().StartWith("Los tachones\n");
    }

    [Fact]
    public async Task HandleAsync_counts_documents_and_chunks()
    {
        var source = new FakeCanonSource([
            new CanonDocument("uno", "# Uno\n\nTexto uno."),
            new CanonDocument("dos", "# Dos\n\nIntro.\n\n## Sección\n\nTexto dos.")
        ]);
        var embedder = new FakeCanonEmbedder(_ => [1, 2, 3]);
        var store = new FakeCanonChunkStore();
        var handler = new IngestCanonHandler(source, embedder, store);

        var result = await handler.HandleAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new CanonIngestResult(2, 3));
        store.Chunks.Should().HaveCount(3);
    }

    [Fact]
    public async Task HandleAsync_propagates_a_source_failure()
    {
        var source = new FakeCanonSource(
            OperationResult<IReadOnlyList<CanonDocument>>.Failure(
                "canon_unavailable",
                "missing"));
        var store = new FakeCanonChunkStore();
        var handler = new IngestCanonHandler(source, new FakeCanonEmbedder(_ => [1, 2, 3]), store);

        var result = await handler.HandleAsync(TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("canon_unavailable");
        store.Calls.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_rejects_empty_canon()
    {
        var source = new FakeCanonSource([new CanonDocument("vacio", "   ")]);
        var store = new FakeCanonChunkStore();
        var handler = new IngestCanonHandler(source, new FakeCanonEmbedder(_ => [1, 2, 3]), store);

        var result = await handler.HandleAsync(TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(Apocrifo.Domain.ErrorCodes.CanonEmpty);
        store.Calls.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_rejects_embeddings_with_the_wrong_dimension()
    {
        var source = new FakeCanonSource([new CanonDocument("doc", "# Doc\n\nTexto.")]);
        var embedder = new FakeCanonEmbedder(_ => [1, 2], dimensions: 3);
        var store = new FakeCanonChunkStore();
        var handler = new IngestCanonHandler(source, embedder, store);

        var result = await handler.HandleAsync(TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(Apocrifo.Domain.ErrorCodes.InvalidEmbedding);
        store.Calls.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_propagates_a_store_failure()
    {
        var source = new FakeCanonSource([new CanonDocument("doc", "# Doc\n\nTexto.")]);
        var store = new FakeCanonChunkStore
        {
            Failure = OperationResult.Failure("canon_index_failed", "db down")
        };
        var handler = new IngestCanonHandler(source, new FakeCanonEmbedder(_ => [1, 2, 3]), store);

        var result = await handler.HandleAsync(TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("canon_index_failed");
        store.Calls.Should().Be(1);
    }

    private sealed class FakeCanonSource : ICanonSource
    {
        private readonly OperationResult<IReadOnlyList<CanonDocument>> _result;

        public FakeCanonSource(IReadOnlyList<CanonDocument> documents)
            : this(OperationResult<IReadOnlyList<CanonDocument>>.Success(documents))
        {
        }

        public FakeCanonSource(OperationResult<IReadOnlyList<CanonDocument>> result)
        {
            _result = result;
        }

        public Task<OperationResult<IReadOnlyList<CanonDocument>>> LoadAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_result);
        }
    }

    private sealed class FakeCanonEmbedder : ICanonEmbedder
    {
        private readonly Func<string, float[]> _embed;

        public FakeCanonEmbedder(Func<string, float[]> embed, int dimensions = 3)
        {
            _embed = embed;
            Dimensions = dimensions;
        }

        public int Dimensions { get; }

        public List<string> Inputs { get; } = [];

        public ReadOnlyMemory<float> Embed(string text)
        {
            Inputs.Add(text);
            return _embed(text);
        }
    }

    private sealed class FakeCanonChunkStore : ICanonChunkStore
    {
        public OperationResult? Failure { get; init; }

        public int Calls { get; private set; }

        public List<EmbeddedCanonChunk> Chunks { get; } = [];

        public Task<OperationResult> ReplaceAsync(
            IReadOnlyList<EmbeddedCanonChunk> chunks,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Failure is not null)
            {
                return Task.FromResult(Failure);
            }

            Chunks.Clear();
            Chunks.AddRange(chunks);
            return Task.FromResult(OperationResult.Success());
        }
    }
}
