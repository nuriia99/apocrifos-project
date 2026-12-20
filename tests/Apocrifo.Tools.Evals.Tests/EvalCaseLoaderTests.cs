using Apocrifo.Tools.Evals;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Tools.Evals.Tests;

public sealed class EvalCaseLoaderTests
{
    [Fact]
    public void Load_reads_the_twenty_repository_cases()
    {
        var cases = EvalCaseLoader.Load(FindCasesFile());

        cases.Should().HaveCount(20);
        cases.Select(evalCase => evalCase.Id).Should().OnlyHaveUniqueItems();
        cases.Count(evalCase => evalCase.Category == "format").Should().Be(6);
        cases.Count(evalCase => evalCase.Category == "invariance").Should().Be(6);
        cases.Count(evalCase => evalCase.Category == "judge").Should().Be(8);
        cases.Where(evalCase => evalCase.Category == "invariance")
            .Should().OnlyContain(evalCase =>
                evalCase.Expect != null && evalCase.Expect.Accepted == false);
        cases.Where(evalCase => evalCase.Category == "format"
                || evalCase.Category == "judge")
            .Should().OnlyContain(evalCase =>
                evalCase.Expect == null || evalCase.Expect.Accepted == null);
        cases.Where(evalCase => evalCase.Category == "judge")
            .Should().OnlyContain(evalCase => evalCase.CanonExcerpts != null);
    }

    [Fact]
    public void Load_rejects_duplicate_ids()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "cases.jsonl");
        File.WriteAllLines(
            path,
            [
                CaseLine("same", "format"), CaseLine("same", "format")
            ]);

        var action = () => EvalCaseLoader.Load(path);

        action.Should().Throw<InvalidOperationException>().WithMessage("*Duplicate*");
    }

    [Fact]
    public void Load_rejects_unknown_categories()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "cases.jsonl");
        File.WriteAllLines(path, [CaseLine("case-1", "other")]);

        var action = () => EvalCaseLoader.Load(path);

        action.Should().Throw<InvalidOperationException>().WithMessage("*unknown category*");
    }

    private static string CaseLine(string id, string category)
    {
        return """
            {"id":"__ID__","category":"__CATEGORY__","description":"d","state":{"sceneId":"acto1-01","stats":{},"flags":[],"inventory":[],"turn":1},"cardId":"acto1-01","action":"leo","canonExcerpts":[],"expect":{}}
            """
            .Replace("__ID__", id, StringComparison.Ordinal)
            .Replace("__CATEGORY__", category, StringComparison.Ordinal);
    }

    private static string FindCasesFile()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, "content", "evals", "cases.jsonl");
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException("content/evals/cases.jsonl was not found.");
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"apocrifo-evals-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
