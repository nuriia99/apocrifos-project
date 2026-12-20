using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Canon;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class FileCanonSourceTests
{
    [Fact]
    public async Task LoadAsync_reads_markdown_documents_sorted_by_file()
    {
        using var directory = new TempDirectory();
        await File.WriteAllTextAsync(
            Path.Combine(directory.Path, "vespera.md"),
            "# Véspera\n\nTexto.",
            TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(
            Path.Combine(directory.Path, "el-canon.md"),
            "# El Canon\n\nTexto.",
            TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(
            Path.Combine(directory.Path, "notas.txt"),
            "ignored",
            TestContext.Current.CancellationToken);

        var result = await new FileCanonSource(directory.Path)
            .LoadAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Select(document => document.Source)
            .Should().Equal("el-canon", "vespera");
        result.Value![0].Markdown.Should().Contain("El Canon");
    }

    [Fact]
    public async Task LoadAsync_returns_canon_unavailable_for_a_missing_directory()
    {
        var missing = Path.Combine(
            Path.GetTempPath(),
            $"apocrifo-canon-missing-{Guid.NewGuid():N}");

        var result = await new FileCanonSource(missing)
            .LoadAsync(TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CanonUnavailable);
    }

    [Fact]
    public async Task LoadAsync_returns_canon_empty_when_there_are_no_markdown_files()
    {
        using var directory = new TempDirectory();
        await File.WriteAllTextAsync(
            Path.Combine(directory.Path, "notas.txt"),
            "ignored",
            TestContext.Current.CancellationToken);

        var result = await new FileCanonSource(directory.Path)
            .LoadAsync(TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CanonEmpty);
    }

    [Fact]
    public async Task LoadAsync_honors_cancellation()
    {
        using var directory = new TempDirectory();
        await File.WriteAllTextAsync(
            Path.Combine(directory.Path, "vespera.md"),
            "# Véspera\n\nTexto.",
            TestContext.Current.CancellationToken);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var action = () => new FileCanonSource(directory.Path).LoadAsync(cancellation.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"apocrifo-canon-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
