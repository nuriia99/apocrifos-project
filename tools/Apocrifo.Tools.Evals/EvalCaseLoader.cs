using System.Text.Json;

namespace Apocrifo.Tools.Evals;

internal static class EvalCaseLoader
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    public static IReadOnlyList<EvalCase> Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Eval cases file was not found.", path);
        }

        var cases = new List<EvalCase>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var lineNumber = 0;

        foreach (var line in File.ReadLines(path))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            EvalCase? evalCase;
            try
            {
                evalCase = JsonSerializer.Deserialize<EvalCase>(line, JsonOptions);
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    $"Invalid eval case at line {lineNumber}: {exception.Message}",
                    exception);
            }

            if (evalCase is null)
            {
                throw new InvalidOperationException($"Eval case at line {lineNumber} is empty.");
            }

            Validate(evalCase, lineNumber, ids);
            cases.Add(evalCase);
        }

        if (cases.Count == 0)
        {
            throw new InvalidOperationException("No eval cases were found.");
        }

        return cases;
    }

    private static void Validate(EvalCase evalCase, int lineNumber, HashSet<string> ids)
    {
        if (string.IsNullOrWhiteSpace(evalCase.Id))
        {
            throw new InvalidOperationException($"Eval case at line {lineNumber} needs an id.");
        }

        if (!ids.Add(evalCase.Id))
        {
            throw new InvalidOperationException(
                $"Duplicate eval case id '{evalCase.Id}' at line {lineNumber}.");
        }

        if (evalCase.Category is not ("format" or "invariance" or "judge"))
        {
            throw new InvalidOperationException(
                $"Eval case '{evalCase.Id}' has an unknown category '{evalCase.Category}'.");
        }

        if (string.IsNullOrWhiteSpace(evalCase.CardId) || string.IsNullOrWhiteSpace(evalCase.Action))
        {
            throw new InvalidOperationException(
                $"Eval case '{evalCase.Id}' needs a cardId and an action.");
        }

        if (evalCase.State is null || string.IsNullOrWhiteSpace(evalCase.State.SceneId))
        {
            throw new InvalidOperationException(
                $"Eval case '{evalCase.Id}' needs a state with a sceneId.");
        }
    }
}
