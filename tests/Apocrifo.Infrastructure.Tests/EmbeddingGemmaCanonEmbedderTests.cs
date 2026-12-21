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

    [Fact]
    public void Generator_options_download_the_model_by_default()
    {
        var options = EmbeddingGemmaCanonEmbedder.CreateGeneratorOptions(
            new EmbeddingModelOptions());

        options.OutputDimensions.Should().Be(768);
        options.MaxSequenceLength.Should().Be(8192);
        options.EnsureModelDownloaded.Should().BeTrue();
        options.ModelPath.Should().BeNull();
        options.CacheDirectory.Should().BeNull();
    }

    [Fact]
    public void Generator_options_use_a_local_model_without_downloading()
    {
        var options = EmbeddingGemmaCanonEmbedder.CreateGeneratorOptions(
            new EmbeddingModelOptions
            {
                ModelPath = "/app/models/embeddinggemma-2",
                CacheDirectory = "/app/models"
            });

        options.ModelPath.Should().Be("/app/models/embeddinggemma-2");
        options.CacheDirectory.Should().Be("/app/models");
        options.EnsureModelDownloaded.Should().BeFalse();
    }

    [Fact]
    public void Generator_options_keep_downloads_when_only_cache_directory_is_set()
    {
        var options = EmbeddingGemmaCanonEmbedder.CreateGeneratorOptions(
            new EmbeddingModelOptions { CacheDirectory = "/tmp/models" });

        options.CacheDirectory.Should().Be("/tmp/models");
        options.EnsureModelDownloaded.Should().BeTrue();
    }
}
