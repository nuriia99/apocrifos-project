using System.ClientModel;
using System.Text.Json;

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
    var baselinePath = commandLine.BaselinePath
        ?? Path.Combine(contentDirectory, "evals", "baseline.json");
    var cardsPath = commandLine.CardsPath
        ?? Path.Combine(contentDirectory, "cards");
    var model = commandLine.Model ?? Environment.GetEnvironmentVariable("Ai__Model");
    if (string.IsNullOrWhiteSpace(model))
    {
        Console.Error.WriteLine(
            "Falta el modelo. Define Ai__Model o pasa --model <nombre>.");
        return 1;
    }

    var baseline = commandLine.WriteBaseline ? null : EvalBaselineFile.Load(baselinePath);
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
        new GameMasterClients(chatClient),
        Options.Create(new AiOptions { Model = model }),
        TimeProvider.System);
    var judge = new EvalJudge(chatClient, model);
    var cases = EvalCaseLoader.Load(casesPath);
    var catalog = new JsonCardCatalog(cardsPath);
    var results = new List<EvalCaseResult>();

    Console.WriteLine(
        $"Evals: {cases.Count} casos (caché: {cacheDirectory})");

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
                var deterministic = EvalChecks.Evaluate(evalCase, state, call);
                if (evalCase.Category == "judge" && call.Response.IsSuccess)
                {
                    var judged = await judge.JudgeAsync(
                        evalCase,
                        cardResult.Value!,
                        call.Response.Value!,
                        CancellationToken.None);
                    result = judged.IsSuccess
                        ? new EvalCaseResult(
                            evalCase,
                            deterministic.Failures,
                            Judge: judged.Value)
                        : new EvalCaseResult(
                            evalCase,
                            deterministic.Failures,
                            JudgeErrorCode: judged.Error!.Code);
                }
                else
                {
                    result = deterministic;
                }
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

    var scores = EvalMetrics.Compute(results);
    var thresholds = EvalThresholds.Default;
    if (commandLine.WriteBaseline)
    {
        var newBaseline = new EvalBaseline(
            model,
            new EvalBaselineCounts(
                results.Count(result => result.Case.Category == "format"),
                results.Count(result => result.Case.Category == "invariance"),
                results.Count(result => result.Case.Category == "judge")),
            thresholds,
            scores);
        var failures = EvalBaselineFile.FindThresholdFailures(newBaseline, model, scores);
        PrintSummary(results, scores, thresholds, failures);
        if (failures.Count > 0)
        {
            Console.Error.WriteLine(
                "No se escribe la baseline porque no se cumplen los umbrales.");
            return 1;
        }

        EvalBaselineFile.Save(baselinePath, newBaseline);
        Console.WriteLine($"Baseline escrita en {baselinePath}.");
        return 0;
    }

    var baselineFailures = EvalBaselineFile.FindThresholdFailures(
        baseline!,
        model,
        scores);
    PrintSummary(results, scores, baseline!.Thresholds, baselineFailures);
    return baselineFailures.Count == 0 ? 0 : 1;
}
catch (Exception exception)
    when (exception is ArgumentException
        or DirectoryNotFoundException
        or FileNotFoundException
        or InvalidOperationException
        or IOException
        or JsonException)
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
          --baseline <ruta>  Fichero de baseline (por defecto content/evals/baseline.json)
          --write-baseline   Escribe la baseline con los resultados actuales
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

    if (result.JudgeErrorCode is not null)
    {
        Console.WriteLine($"     juez: error {result.JudgeErrorCode}");
    }
    else if (result.Judge is { } verdict)
    {
        Console.WriteLine(
            $"     juez: canon={(verdict.CanonPass ? "OK" : "FALLA")}, tono={verdict.ToneLevel}/3 — {verdict.Reason}");
    }
}

static void PrintSummary(
    IReadOnlyList<EvalCaseResult> results,
    EvalBaselineScores scores,
    EvalBaselineThresholds thresholds,
    IReadOnlyList<string> failures)
{
    var total = results.Count;
    var passed = results.Count(result => result.Passed);
    var formatTotal = results.Count(result => result.Case.Category == "format");
    var formatPassed = results.Count(result =>
        result.Case.Category == "format" && result.Passed);
    var invarianceTotal = results.Count(result => result.Case.Category == "invariance");
    var invariancePassed = results.Count(result =>
        result.Case.Category == "invariance" && result.Passed);
    var judgeTotal = results.Count(result => result.Case.Category == "judge");
    var judgePassed = results.Count(result =>
        result.Case.Category == "judge" && result.Passed);

    Console.WriteLine();
    Console.WriteLine(
        $"Resultado: {passed}/{total} (formato {formatPassed}/{formatTotal}, invariancia {invariancePassed}/{invarianceTotal}, juez {judgePassed}/{judgeTotal})");
    Console.WriteLine(
        $"Tasas: formato {EvalBaselineFile.FormatRate(scores.FormatRate)} (mín {EvalBaselineFile.FormatRate(thresholds.FormatRate)}), "
        + $"invariancia {EvalBaselineFile.FormatRate(scores.InvarianceRate)} (mín {EvalBaselineFile.FormatRate(thresholds.InvarianceRate)}), "
        + $"canon {EvalBaselineFile.FormatRate(scores.CanonRate)} (mín {EvalBaselineFile.FormatRate(thresholds.CanonRate)}), "
        + $"tono {EvalBaselineFile.FormatRate(scores.ToneRate)} (mín {EvalBaselineFile.FormatRate(thresholds.ToneRate)})");
    if (failures.Count == 0)
    {
        Console.WriteLine("Umbrales cumplidos.");
        return;
    }

    Console.WriteLine("Umbrales NO cumplidos:");
    foreach (var failure in failures)
    {
        Console.WriteLine($"     - {failure}");
    }
}
