using Apocrifo.Application.Contracts;

using Microsoft.Extensions.VectorData;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class CanonChunkRecord
{
    [VectorStoreKey(StorageName = "id")]
    public string Id { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "source")]
    public string Source { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "heading")]
    public string Heading { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "citation")]
    public string Citation { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "content", IsFullTextIndexed = true)]
    public string Content { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    [VectorStoreVector(
        SmartComponentsCanonEmbedder.EmbeddingDimensions,
        StorageName = "embedding",
        IndexKind = IndexKind.Hnsw,
        DistanceFunction = DistanceFunction.CosineDistance)]
    public ReadOnlyMemory<float> Embedding { get; set; }

    public static CanonChunkRecord From(EmbeddedCanonChunk chunk, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        return new CanonChunkRecord
        {
            Id = chunk.Chunk.Id,
            Source = chunk.Chunk.Source,
            Heading = chunk.Chunk.Heading,
            Citation = chunk.Chunk.Citation,
            Content = chunk.Chunk.Content,
            UpdatedAt = updatedAt,
            Embedding = chunk.Embedding
        };
    }
}
