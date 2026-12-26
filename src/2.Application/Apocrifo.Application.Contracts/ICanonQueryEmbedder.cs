namespace Apocrifo.Application.Contracts;

public interface ICanonQueryEmbedder
{
    int Dimensions { get; }

    Task<ReadOnlyMemory<float>> EmbedQueryAsync(
        string query,
        CancellationToken cancellationToken = default);
}
