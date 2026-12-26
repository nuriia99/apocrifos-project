using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.Infrastructure.Impl;
using Apocrifo.Infrastructure.Impl.Canon;
using Apocrifo.Infrastructure.Impl.Cards;
using Apocrifo.Infrastructure.Impl.Sessions;

using ElBruno.LocalEmbeddings.EmbeddingGemma;
using ElBruno.LocalEmbeddings.EmbeddingGemma.Options;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

var command = args.Length > 0 ? args[0] : "play";
try
{
    return command switch
    {
        "play" => await PlayAsync(args),
        "ingest" => await IngestAsync(args),
        "search" => await SearchAsync(args),
        "download-model" => await DownloadModelAsync(args),
        _ => Usage()
    };
}
catch (Exception exception)
    when (exception is DirectoryNotFoundException or InvalidOperationException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

static int Usage()
{
    Console.Error.WriteLine("Uso:");
    Console.Error.WriteLine("  Apocrifo.Tools.Cli play [ruta-cartas]");
    Console.Error.WriteLine("  Apocrifo.Tools.Cli ingest [ruta-canon]");
    Console.Error.WriteLine("  Apocrifo.Tools.Cli search <consulta>");
    Console.Error.WriteLine("  Apocrifo.Tools.Cli download-model [ruta-caché]");
    Console.Error.WriteLine("    (ingest y search usan ConnectionStrings__Default y Embeddings__ModelPath/Embeddings__CacheDirectory)");
    return 1;
}

static async Task<int> PlayAsync(string[] args)
{
    var cardsPath = args.Length > 1 ? Path.GetFullPath(args[1]) : FindContentDirectory("cards");
    var services = new ServiceCollection();
    services.AddApplication();
    services.AddSingleton<ICardCatalog>(new JsonCardCatalog(cardsPath));
    services.AddSingleton<ISessionRepository, InMemorySessionRepository>();

    using var provider = services.BuildServiceProvider();
    using var scope = provider.CreateScope();

    var startSession = scope.ServiceProvider.GetRequiredService<StartSessionHandler>();
    var playChoice = scope.ServiceProvider.GetRequiredService<PlayChoiceHandler>();
    var cards = scope.ServiceProvider.GetRequiredService<ICardCatalog>();

    Console.WriteLine(StoryText.Prologue);
    Console.WriteLine();

    var started = await startSession.HandleAsync(
        StartSessionHandler.DefaultStartCardId,
        CancellationToken.None);
    if (started.IsFailure)
    {
        Console.Error.WriteLine($"No se pudo iniciar la partida: {started.Error!.Message}");
        return 1;
    }

    var sessionToken = started.Value!.SessionToken;
    var state = started.Value.Session.State;

    while (true)
    {
        var cardResult = await cards.GetByIdAsync(state.SceneId, CancellationToken.None);
        if (cardResult.IsFailure)
        {
            Console.Error.WriteLine($"No se encontró la carta '{state.SceneId}': {cardResult.Error!.Message}");
            return 1;
        }

        var card = cardResult.Value!;
        Render(card, state);

        if (card.Type == CardType.Ending)
        {
            Console.WriteLine("Fin de la muestra.");
            return 0;
        }

        Console.Write("Elige una opción (número) o q para salir: ");
        var input = Console.ReadLine();
        if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (!int.TryParse(input, out var index) || index < 1 || index > card.Choices.Count)
        {
            Console.WriteLine("Opción inválida.");
            continue;
        }

        var choice = card.Choices[index - 1];
        var played = await playChoice.HandleAsync(sessionToken, choice.Id, CancellationToken.None);
        if (played.IsFailure)
        {
            Console.WriteLine($"No es posible: {played.Error!.Message}");
            continue;
        }

        state = played.Value!.State;
    }
}

static async Task<int> IngestAsync(string[] args)
{
    var canonPath = args.Length > 1 ? Path.GetFullPath(args[1]) : FindContentDirectory("canon");
    var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        Console.Error.WriteLine(
            "Falta ConnectionStrings__Default. Ejemplo: $env:ConnectionStrings__Default = \"Host=localhost;Port=5433;Database=apocrifo;Username=apocrifo;Password=apocrifo_dev\"");
        return 1;
    }

    var services = new ServiceCollection();
    services.AddApplication();
    services.AddCanonIngestion(connectionString, canonPath, GetEmbeddingOptions());
    services.AddScoped<IngestCanonHandler>();

    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var handler = scope.ServiceProvider.GetRequiredService<IngestCanonHandler>();

    var result = await handler.HandleAsync(CancellationToken.None);
    if (result.IsFailure)
    {
        Console.Error.WriteLine($"No se pudo ingerir el canon: {result.Error!.Message}");
        return 1;
    }

    Console.WriteLine(
        $"Canon ingerido: {result.Value!.DocumentCount} documentos, {result.Value.ChunkCount} fragmentos.");
    return 0;
}

static async Task<int> SearchAsync(string[] args)
{
    var query = string.Join(' ', args.Skip(1)).Trim();
    if (query.Length == 0)
    {
        return Usage();
    }

    var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        Console.Error.WriteLine(
            "Falta ConnectionStrings__Default. Ejemplo: $env:ConnectionStrings__Default = \"Host=localhost;Port=5433;Database=apocrifo;Username=apocrifo;Password=apocrifo_dev\"");
        return 1;
    }

    var services = new ServiceCollection();
    services.AddApplication();
    services.AddCanonSearch(connectionString, GetEmbeddingOptions());

    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var searcher = scope.ServiceProvider.GetRequiredService<ICanonSearcher>();
    var searchOptions = scope.ServiceProvider
        .GetRequiredService<IOptions<CanonSearchOptions>>()
        .Value;

    var result = await searcher.SearchAsync(
        query,
        searchOptions.DefaultMaxResults,
        CancellationToken.None);
    if (result.IsFailure)
    {
        Console.Error.WriteLine($"No se pudo buscar en el canon: {result.Error!.Message}");
        return 1;
    }

    var hits = result.Value!;
    if (hits.Count == 0)
    {
        Console.WriteLine("Sin resultados en el canon.");
        return 0;
    }

    for (var index = 0; index < hits.Count; index++)
    {
        var hit = hits[index];
        Console.WriteLine();
        Console.WriteLine(
            $"{index + 1}. {hit.Chunk.Citation} — {hit.Chunk.Heading} (score {hit.Score:F4}, vector {hit.VectorScore:F3}, léxico {hit.LexicalScore:F3})");
        Console.WriteLine(Truncate(hit.Chunk.Content, 240));
    }

    return 0;
}

static async Task<int> DownloadModelAsync(string[] args)
{
    var cacheDirectory = args.Length > 1
        ? Path.GetFullPath(args[1])
        : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ElBruno",
            "LocalEmbeddings",
            "models");
    Directory.CreateDirectory(cacheDirectory);

    var options = new EmbeddingGemmaOptions
    {
        OutputDimensions = EmbeddingGemmaCanonEmbedder.EmbeddingDimensions,
        CacheDirectory = cacheDirectory,
        EnsureModelDownloaded = true
    };

    await using var generator = await EmbeddingGemmaEmbeddingGenerator.CreateAsync(
        options,
        CancellationToken.None);
    Console.WriteLine(
        $"Modelo de embeddings listo en {Path.Combine(cacheDirectory, "embeddinggemma-2")}.");
    return 0;
}

static EmbeddingModelOptions GetEmbeddingOptions()
{
    return new EmbeddingModelOptions
    {
        ModelPath = Environment.GetEnvironmentVariable("Embeddings__ModelPath"),
        CacheDirectory = Environment.GetEnvironmentVariable("Embeddings__CacheDirectory")
    };
}

static string Truncate(string text, int maxLength)
{
    var singleLine = text.ReplaceLineEndings(" ");
    return singleLine.Length <= maxLength
        ? singleLine
        : $"{singleLine[..maxLength]}…";
}

static void Render(Card card, GameState state)
{
    Console.WriteLine();
    Console.WriteLine($"— {card.Title} (acto {card.Act}, turno {state.Turn})");
    Console.WriteLine(card.Body);
    Console.WriteLine();

    for (var index = 0; index < card.Choices.Count; index++)
    {
        var choice = card.Choices[index];
        var requirement = string.IsNullOrWhiteSpace(choice.Requires)
            ? string.Empty
            : $" [requiere {choice.Requires}]";
        Console.WriteLine($"  {index + 1}. {choice.Text}{requirement}");
    }
}

static string FindContentDirectory(string name)
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content", name);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }
    }

    throw new DirectoryNotFoundException(
        $"No se encontró 'content/{name}'. Ejecuta desde la raíz del repo o pasa la ruta como argumento.");
}
