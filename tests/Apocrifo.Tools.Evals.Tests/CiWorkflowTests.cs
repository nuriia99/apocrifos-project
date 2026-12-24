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

    [Fact]
    public void Db_workflow_migrates_and_ingests_with_the_neon_secret()
    {
        var workflow = File.ReadAllText(FindRepoFile(".github/workflows/db.yml"));

        workflow.Should().Contain("workflow_dispatch");
        workflow.Should().Contain("secrets.NEON_CONNECTION_STRING");
        workflow.Should().Contain("dotnet ef database update");
        workflow.Split("ConnectionStrings__Default: ${{ secrets.NEON_CONNECTION_STRING }}")
            .Should()
            .HaveCount(3);
        workflow.Should().NotContain("python");
        workflow.Should().Contain(" ingest");
    }

    [Fact]
    public void Cd_workflow_wires_the_neon_connection_when_the_secret_exists()
    {
        var workflow = File.ReadAllText(FindRepoFile(".github/workflows/cd.yml"));

        workflow.Should().Contain("secrets.NEON_CONNECTION_STRING");
        workflow.Should().Contain("connectionstrings-default");
        workflow.Should().Contain("ConnectionStrings__Default=secretref:connectionstrings-default");
        workflow.Should().NotContain("python");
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
