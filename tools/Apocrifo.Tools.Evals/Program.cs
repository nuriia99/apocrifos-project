using System.ClientModel;

using Apocrifo.Application.Contracts;
using Apocrifo.Infrastructure.Impl.Ai;
using Apocrifo.Infrastructure.Impl.Cards;
using Apocrifo.Tools.Evals;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

using OpenAI;

if (args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return 0;
}

try
{
    var commandLine = EvalCommandLine.Parse(args);
    var contentDirectory = EvalPaths.FindContentDirectory();
    var casesPath = commandLine.CasesPath
        ?? Path.Combine(contentDirectory, "evals", "cases.jsonl");
    var cacheDirectory = commandLine.CacheDirectory
        ?? Path.Combine(contentDirectory, "evals", "cache");
    var cardsPath = commandLine.CardsPath
        ?? Path.Combine(contentDirectory, "cards");
    var model = commandLine.Model ?? Environment.GetEnvironmentVariable("Ai__Model");
    if (string.IsNullOrWhiteSpace(model))
    {
        Console.Error.WriteLine(
            "Falta el modelo. Define Ai__Model o pasa --model <nombre>.");
        return 1;
    }

    var endpoint = Environment.GetEnvironmentVariable("Ai__Endpoint");
    var apiKey = Environment.GetEnvironmentVariable("Ai__ApiKey");
    Func<IChatClient>? liveFactory =
        string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey)
            ? null
            : () => CreateLiveClient(endpoint, apiKey, model);

    var chatClient = new EvalCachingChatClient(
        liveFactory,
        cacheDirectory,
        commandLine.Refresh,
        commandLine.LiveDelay);
    var master = new ChatClientGameMaster(
        chatClient,
        Options.Create(new AiOptions { Model = model }),
        TimeProvider.System);
    var cases = EvalCaseLoader.Load(casesPath);
    var catalog = new JsonCardCatalog(cardsPath);
    var results = new List<EvalCaseResult>();

    Console.WriteLine(
        $"Evals deterministas: {cases.Count} casos (caché: {cacheDirectory})");

    foreach (var evalCase in cases)
    {
        EvalCaseResult result;
        var cardResult = await catalog.GetByIdAsync(evalCase.CardId, CancellationToken.None);
        if (cardResult.IsFailure)
        {
            result = new EvalCaseResult(
                evalCase,
                [$"card-not-found:{evalCase.CardId}"]);
        }
        else
        {
            var state = evalCase.State.ToGameState();
            var request = new MasterRequest(
                state,
                cardResult.Value!,
                evalCase.Action,
                CanonExcerpts: evalCase.CanonExcerpts);
            try
            {
                var call = await master.RespondAsync(request, CancellationToken.None);
                result = EvalChecks.Evaluate(evalCase, state, call);
            }
            catch (Exception exception)
            {
                result = new EvalCaseResult(
                    evalCase,
                    [$"exception:{exception.GetType().Name}:{exception.Message}"]);
            }
        }

        results.Add(result);
        PrintResult(result);
    }

    PrintSummary(results);
    return results.All(result => result.Passed) ? 0 : 1;
}
catch (Exception exception)
    when (exception is ArgumentException
        or DirectoryNotFoundException
        or FileNotFoundException
        or InvalidOperationException
        or IOException)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        Uso: Apocrifo.Tools.Evals [opciones]

          --cases <ruta>     Fichero JSONL de casos (por defecto content/evals/cases.jsonl)
          --cards <ruta>     Carpeta de cartas (por defecto content/cards)
          --cache <ruta>     Carpeta de respuestas cacheadas (por defecto content/evals/cache)
          --model <nombre>   Modelo a evaluar (o variable Ai__Model)
          --refresh          Ignora la caché y vuelve a llamar al modelo
          --delay-ms <ms>    Pausa tras cada llamada real al modelo (por defecto 0)
          -h, --help         Muestra esta ayuda

        Variables para generar respuestas nuevas: Ai__Endpoint, Ai__ApiKey y Ai__Model.
        """);
}

static IChatClient CreateLiveClient(string endpoint, string apiKey, string model)
{
    var client = new OpenAIClient(
        new ApiKeyCredential(apiKey),
        new OpenAIClientOptions
        {
            Endpoint = new Uri(endpoint, UriKind.Absolute)
        });

    return client.GetChatClient(model).AsIChatClient();
}

static void PrintResult(EvalCaseResult result)
{
    Console.WriteLine(
        $"{(result.Passed ? "PASS" : "FAIL")} {result.Case.Id} [{result.Case.Category}] {result.Case.Description}");
    foreach (var failure in result.Failures)
    {
        Console.WriteLine($"     - {failure}");
    }
}

static void PrintSummary(IReadOnlyList<EvalCaseResult> results)
{
    var total = results.Count;
    var passed = results.Count(result => result.Passed);
    var formatTotal = results.Count(result => result.Case.Category == "format");
    var formatPassed = results.Count(result =>
        result.Case.Category == "format" && result.Passed);
    var invarianceTotal = results.Count(result => result.Case.Category == "invariance");
    var invariancePassed = results.Count(result =>
        result.Case.Category == "invariance" && result.Passed);

    Console.WriteLine();
    Console.WriteLine(
        $"Resultado: {passed}/{total} (formato {formatPassed}/{formatTotal}, invariancia {invariancePassed}/{invarianceTotal})");
}
