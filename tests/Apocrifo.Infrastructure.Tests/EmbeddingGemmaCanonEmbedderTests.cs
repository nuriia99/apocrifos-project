using Apocrifo.Infrastructure.Impl.Canon;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class EmbeddingGemmaCanonEmbedderTests
{
    [Fact]
    public void Dimensions_is_768()
    {
        var embedder = new EmbeddingGemmaCanonEmbedder();

        embedder.Dimensions.Should().Be(768);
    }

    [Fact]
    public async Task EmbedDocumentAsync_rejects_blank_content_before_loading_the_model()
    {
        await using var embedder = new EmbeddingGemmaCanonEmbedder();

        var action = () => embedder.EmbedDocumentAsync("Los tachones", " ");

        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task EmbedQueryAsync_rejects_blank_query_before_loading_the_model()
    {
        await using var embedder = new EmbeddingGemmaCanonEmbedder();

        var action = () => embedder.EmbedQueryAsync(" ");

        await action.Should().ThrowAsync<ArgumentException>();
    }
}
