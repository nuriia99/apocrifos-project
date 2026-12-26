namespace Apocrifo.Application.Contracts;

public interface ICanonDocumentEmbedder
{
    int Dimensions { get; }

    Task<ReadOnlyMemory<float>> EmbedDocumentAsync(
        string heading,
        string content,
        CancellationToken cancellationToken = default);
}
