namespace Apocrifo.Application.Contracts;

public interface ICanonEmbedder
{
    int Dimensions { get; }

    Task<ReadOnlyMemory<float>> EmbedDocumentAsync(
        string heading,
        string content,
        CancellationToken cancellationToken = default);

    Task<ReadOnlyMemory<float>> EmbedQueryAsync(
        string query,
        CancellationToken cancellationToken = default);
}
