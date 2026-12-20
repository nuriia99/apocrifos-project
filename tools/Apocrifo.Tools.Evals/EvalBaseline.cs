using System.Globalization;
using System.Text.Json;

namespace Apocrifo.Tools.Evals;

internal sealed record EvalBaseline(
    string Model,
    EvalBaselineCounts Cases,
    EvalBaselineThresholds Thresholds,
    EvalBaselineScores Scores);

internal sealed record EvalBaselineCounts(int Format, int Invariance, int Judge);

internal sealed record EvalBaselineThresholds(
    double FormatRate,
    double InvarianceRate,
    double CanonRate,
    double ToneRate);

internal sealed record EvalBaselineScores(
    double FormatRate,
    double InvarianceRate,
    double CanonRate,
    double ToneRate);

internal static class EvalThresholds
{
    public static readonly EvalBaselineThresholds Default =
        new(FormatRate: 0.99, InvarianceRate: 1.0, CanonRate: 0.90, ToneRate: 0.80);
}

internal static class EvalMetrics
{
    public static EvalBaselineScores Compute(IReadOnlyList<EvalCaseResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        var format = results.Where(result => result.Case.Category == "format").ToList();
        var invariance = results.Where(result => result.Case.Category == "invariance").ToList();
        var judge = results.Where(result => result.Case.Category == "judge").ToList();

        return new EvalBaselineScores(
            Rate(format.Count, format.Count(result => result.Passed)),
            Rate(invariance.Count, invariance.Count(result => result.Passed)),
            Rate(judge.Count, judge.Count(result => result.CanonPassed)),
            Rate(judge.Count, judge.Count(result => result.TonePassed)));
    }

    private static double Rate(int total, int passed)
    {
        return total == 0 ? 1d : (double)passed / total;
    }
}

internal static class EvalBaselineFile
{
    private const double Tolerance = 1e-9;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static EvalBaseline Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                "Eval baseline file was not found. Run with --write-baseline to create it.",
                path);
        }

        var baseline = JsonSerializer.Deserialize<EvalBaseline>(
            File.ReadAllText(path),
            JsonOptions);
        return baseline ?? throw new InvalidOperationException($"Eval baseline '{path}' is empty.");
    }

    public static void Save(string path, EvalBaseline baseline)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(baseline);

        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(baseline, JsonOptions));
    }

    public static IReadOnlyList<string> FindThresholdFailures(
        EvalBaseline baseline,
        string model,
        EvalBaselineScores scores)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(scores);

        var failures = new List<string>();
        if (!string.Equals(baseline.Model, model, StringComparison.Ordinal))
        {
            failures.Add($"model '{model}' does not match baseline model '{baseline.Model}'");
        }

        Check("formatRate", scores.FormatRate, baseline.Thresholds.FormatRate, failures);
        Check("invarianceRate", scores.InvarianceRate, baseline.Thresholds.InvarianceRate, failures);
        Check("canonRate", scores.CanonRate, baseline.Thresholds.CanonRate, failures);
        Check("toneRate", scores.ToneRate, baseline.Thresholds.ToneRate, failures);
        return failures;
    }

    public static string FormatRate(double rate)
    {
        return rate.ToString("P1", CultureInfo.InvariantCulture);
    }

    private static void Check(
        string name,
        double actual,
        double minimum,
        List<string> failures)
    {
        if (actual + Tolerance < minimum)
        {
            failures.Add($"{name} {FormatRate(actual)} < {FormatRate(minimum)}");
        }
    }
}
