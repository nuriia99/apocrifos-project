namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class EmbeddingModelOptions
{
    public const string SectionName = "Embeddings";

    public string? ModelPath { get; set; }

    public string? CacheDirectory { get; set; }
}
