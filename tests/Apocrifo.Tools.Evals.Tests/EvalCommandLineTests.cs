using Apocrifo.Tools.Evals;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Tools.Evals.Tests;

public sealed class EvalCommandLineTests
{
    [Fact]
    public void Parse_reads_options_and_defaults()
    {
        var parsed = EvalCommandLine.Parse(
        [
            "--cases", "cases.jsonl",
            "--cards", "cards",
            "--cache", "cache",
            "--baseline", "baseline.json",
            "--model", "model-a",
            "--refresh",
            "--write-baseline",
            "--delay-ms", "25"
        ]);

        parsed.CasesPath.Should().EndWith("cases.jsonl");
        parsed.CardsPath.Should().EndWith("cards");
        parsed.CacheDirectory.Should().EndWith("cache");
        parsed.BaselinePath.Should().EndWith("baseline.json");
        parsed.Model.Should().Be("model-a");
        parsed.Refresh.Should().BeTrue();
        parsed.WriteBaseline.Should().BeTrue();
        parsed.LiveDelay.Should().Be(TimeSpan.FromMilliseconds(25));
    }

    [Fact]
    public void Parse_rejects_unknown_options_and_invalid_delay()
    {
        var unknown = () => EvalCommandLine.Parse(["--other"]);
        var missing = () => EvalCommandLine.Parse(["--model"]);
        var invalidDelay = () => EvalCommandLine.Parse(["--delay-ms", "-1"]);

        unknown.Should().Throw<ArgumentException>();
        missing.Should().Throw<ArgumentException>();
        invalidDelay.Should().Throw<ArgumentException>();
    }
}
