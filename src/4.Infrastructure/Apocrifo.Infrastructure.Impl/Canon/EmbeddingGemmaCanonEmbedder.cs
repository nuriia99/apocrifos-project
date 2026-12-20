using Apocrifo.Application.Contracts;

using ElBruno.LocalEmbeddings;
using ElBruno.LocalEmbeddings.EmbeddingGemma;
using ElBruno.LocalEmbeddings.EmbeddingGemma.Options;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class EmbeddingGemmaCanonEmbedder : ICanonEmbedder, IAsyncDisposable
{
    public const int EmbeddingDimensions = 768;

    private readonly EmbeddingGemmaOptions _options = new()
    {
        OutputDimensions = EmbeddingDimensions,
        MaxSequenceLength = 8192
    };

    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private EmbeddingGemmaEmbeddingGenerator? _generator;

    public int Dimensions => EmbeddingDimensions;

    public async Task<ReadOnlyMemory<float>> EmbedDocumentAsync(
        string heading,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        var generator = await GetGeneratorAsync(cancellationToken);
        var title = string.IsNullOrWhiteSpace(heading) ? null : heading;
        var input = EmbeddingGemmaPrompts.CreateDocument(content, title);
        var embedding = await generator.GenerateEmbeddingAsync(
            input,
            cancellationToken: cancellationToken);

        if (embedding.Vector.Length != Dimensions)
        {
            throw new InvalidOperationException(
                $"The embedding model returned {embedding.Vector.Length} dimensions; expected {Dimensions}.");
        }

        return embedding.Vector;
    }

    public async ValueTask DisposeAsync()
    {
        if (_generator is not null)
        {
            await _generator.DisposeAsync();
            _generator = null;
        }

        _initializeLock.Dispose();
    }

    private async Task<EmbeddingGemmaEmbeddingGenerator> GetGeneratorAsync(
        CancellationToken cancellationToken)
    {
        if (_generator is not null)
        {
            return _generator;
        }

        await _initializeLock.WaitAsync(cancellationToken);
        try
        {
            _generator ??= await EmbeddingGemmaEmbeddingGenerator.CreateAsync(
                _options,
                cancellationToken);
            return _generator;
        }
        finally
        {
            _initializeLock.Release();
        }
    }
}
