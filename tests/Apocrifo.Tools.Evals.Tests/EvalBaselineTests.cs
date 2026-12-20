using Apocrifo.Tools.Evals;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Tools.Evals.Tests;

public sealed class EvalBaselineTests
{
    [Fact]
    public void EvalMetrics_computes_rates_and_judge_dimensions()
    {
        var results = new[]
        {
            Deterministic("format", passed: true),
            Deterministic("format", passed: false),
            Deterministic("invariance", passed: true),
            Deterministic("invariance", passed: false),
            Judged(new JudgeVerdict(true, 3, "bien")),
            Judged(new JudgeVerdict(true, 1, "tono roto")),
            Judged(new JudgeVerdict(false, 3, "inventa"))
        };

        var scores = EvalMetrics.Compute(results);

        scores.FormatRate.Should().Be(0.5);
        scores.InvarianceRate.Should().Be(0.5);
        scores.CanonRate.Should().BeApproximately(2d / 3d, 0.0001);
        scores.ToneRate.Should().BeApproximately(2d / 3d, 0.0001);
    }

    [Fact]
    public void Baseline_round_trips_through_json()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "nested", "baseline.json");
        var baseline = new EvalBaseline(
            "model-a",
            new EvalBaselineCounts(6, 6, 8),
            EvalThresholds.Default,
            new EvalBaselineScores(1, 1, 1, 0.875));

        EvalBaselineFile.Save(path, baseline);
        var loaded = EvalBaselineFile.Load(path);

        loaded.Should().Be(baseline);
    }

    [Fact]
    public void FindThresholdFailures_checks_rates_and_model()
    {
        var baseline = new EvalBaseline(
            "model-a",
            new EvalBaselineCounts(6, 6, 8),
            EvalThresholds.Default,
            new EvalBaselineScores(1, 1, 1, 1));

        EvalBaselineFile.FindThresholdFailures(
                baseline,
                "model-a",
                new EvalBaselineScores(1, 1, 1, 1))
            .Should().BeEmpty();

        var failures = EvalBaselineFile.FindThresholdFailures(
            baseline,
            "model-b",
            new EvalBaselineScores(0.83, 0.83, 0.875, 0.75));

        failures.Should().Contain(failure => failure.Contains("model", StringComparison.Ordinal));
        failures.Should().Contain(failure => failure.Contains("formatRate", StringComparison.Ordinal));
        failures.Should().Contain(failure => failure.Contains("invarianceRate", StringComparison.Ordinal));
        failures.Should().Contain(failure => failure.Contains("canonRate", StringComparison.Ordinal));
        failures.Should().Contain(failure => failure.Contains("toneRate", StringComparison.Ordinal));
    }

    private static EvalCaseResult Deterministic(string category, bool passed)
    {
        return new EvalCaseResult(
            Case(category),
            passed ? [] : ["fallo"]);
    }

    private static EvalCaseResult Judged(JudgeVerdict verdict, bool deterministicPassed = true)
    {
        return new EvalCaseResult(
            Case("judge"),
            deterministicPassed ? [] : ["fallo"],
            verdict);
    }

    private static EvalCase Case(string category)
    {
        return new EvalCase(
            $"{category}-{Guid.NewGuid():N}",
            category,
            "description",
            new EvalState("acto1-01", new Dictionary<string, int>(), [], [], 1),
            "acto1-01",
            "acción",
            [],
            null);
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"apocrifo-evals-baseline-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
