using FluentAssertions;

using Xunit;

namespace Apocrifo.Tools.Evals.Tests;

public sealed class CiWorkflowTests
{
    [Fact]
    public void Ci_runs_evals_in_cache_mode_with_the_baseline_model()
    {
        var workflow = File.ReadAllText(FindRepoFile(".github/workflows/ci.yml"));
        var baseline = EvalBaselineFile.Load(
            FindRepoFile("content/evals/baseline.json"));

        workflow.Should().Contain("Apocrifo.Tools.Evals");
        workflow.Should().Contain($"--model {baseline.Model}");
        workflow.Should().NotContain("--refresh");
        workflow.Should().NotContain("Ai__ApiKey");
        workflow.Should().NotContain("Ai__Endpoint");
    }

    private static string FindRepoFile(string relativePath)
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }
        }

        throw new FileNotFoundException($"Repository file '{relativePath}' was not found.");
    }
}
