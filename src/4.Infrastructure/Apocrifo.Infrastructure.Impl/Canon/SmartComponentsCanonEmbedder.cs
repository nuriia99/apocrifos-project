using Apocrifo.Application.Contracts;

using SmartComponents.LocalEmbeddings;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class SmartComponentsCanonEmbedder : ICanonEmbedder, IDisposable
{
    public const int EmbeddingDimensions = 384;

    private readonly LocalEmbedder _embedder = new();

    public int Dimensions => EmbeddingDimensions;

    public ReadOnlyMemory<float> Embed(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var values = _embedder.Embed(text).Values;
        if (values.Length != Dimensions)
        {
            throw new InvalidOperationException(
                $"The local embedding model returned {values.Length} dimensions; expected {Dimensions}.");
        }

        return values;
    }

    public void Dispose()
    {
        _embedder.Dispose();
    }
}
