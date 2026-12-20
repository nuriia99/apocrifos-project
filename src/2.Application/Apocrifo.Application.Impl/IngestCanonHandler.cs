using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class IngestCanonHandler(
    ICanonSource source,
    ICanonEmbedder embedder,
    ICanonChunkStore store)
{
    public async Task<OperationResult<CanonIngestResult>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        var documentsResult = await source.LoadAsync(cancellationToken);
        if (documentsResult.IsFailure)
        {
            return documentsResult.ToFailure<CanonIngestResult>();
        }

        var documents = documentsResult.Value!;
        var embedded = new List<EmbeddedCanonChunk>();
        foreach (var document in documents)
        {
            foreach (var chunk in CanonChunker.Chunk(document))
            {
                var embedding = embedder.Embed(BuildEmbeddingText(chunk));
                if (embedding.Length != embedder.Dimensions)
                {
                    return OperationResult<CanonIngestResult>.Failure(
                        ErrorCodes.InvalidEmbedding,
                        $"Chunk '{chunk.Id}' produced {embedding.Length} dimensions; expected {embedder.Dimensions}.");
                }

                embedded.Add(new EmbeddedCanonChunk(chunk, embedding));
            }
        }

        if (embedded.Count == 0)
        {
            return OperationResult<CanonIngestResult>.Failure(
                ErrorCodes.CanonEmpty,
                "The canon does not contain any indexable chunks.");
        }

        var saved = await store.ReplaceAsync(embedded, cancellationToken);
        if (saved.IsFailure)
        {
            return saved.ToFailure<CanonIngestResult>();
        }

        return OperationResult<CanonIngestResult>.Success(
            new CanonIngestResult(documents.Count, embedded.Count));
    }

    private static string BuildEmbeddingText(CanonChunk chunk)
    {
        return string.IsNullOrWhiteSpace(chunk.Heading)
            ? chunk.Content
            : $"{chunk.Heading}\n{chunk.Content}";
    }
}
