using Apocrifo.Application.Contracts;

using ElBruno.LocalEmbeddings;
using ElBruno.LocalEmbeddings.EmbeddingGemma;
using ElBruno.LocalEmbeddings.EmbeddingGemma.Options;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class EmbeddingGemmaCanonEmbedder : ICanonQueryEmbedder, ICanonDocumentEmbedder, IAsyncDisposable
{
    public const int EmbeddingDimensions = 768;
    private const int MaxSequenceLength = 8192;

    private readonly EmbeddingGemmaOptions _options;

    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private EmbeddingGemmaEmbeddingGenerator? _generator;

    public EmbeddingGemmaCanonEmbedder(EmbeddingModelOptions? options = null)
    {
        _options = CreateGeneratorOptions(options ?? new EmbeddingModelOptions());
    }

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
        return await GenerateAsync(generator, input, cancellationToken);
    }

    public async Task<ReadOnlyMemory<float>> EmbedQueryAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var generator = await GetGeneratorAsync(cancellationToken);
        var input = EmbeddingGemmaPrompts.CreateSearchQuery(query);
        return await GenerateAsync(generator, input, cancellationToken);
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

    internal static EmbeddingGemmaOptions CreateGeneratorOptions(EmbeddingModelOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var generatorOptions = new EmbeddingGemmaOptions
        {
            OutputDimensions = EmbeddingDimensions,
            MaxSequenceLength = MaxSequenceLength,
            EnsureModelDownloaded = string.IsNullOrWhiteSpace(options.ModelPath)
        };

        if (!string.IsNullOrWhiteSpace(options.ModelPath))
        {
            generatorOptions.ModelPath = options.ModelPath;
        }

        if (!string.IsNullOrWhiteSpace(options.CacheDirectory))
        {
            generatorOptions.CacheDirectory = options.CacheDirectory;
        }

        return generatorOptions;
    }

    private async Task<ReadOnlyMemory<float>> GenerateAsync(
        EmbeddingGemmaEmbeddingGenerator generator,
        string input,
        CancellationToken cancellationToken)
    {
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
