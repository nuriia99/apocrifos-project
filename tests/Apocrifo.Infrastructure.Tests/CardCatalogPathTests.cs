using Apocrifo.Infrastructure.Impl.Cards;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class CardCatalogPathTests
{
    [Fact]
    public void Resolve_uses_the_configured_relative_path()
    {
        using var temporary = new TemporaryDirectory();
        var cards = CreateCardsDirectory(temporary.Path);

        var resolved = CardCatalogPath.Resolve("content/cards", temporary.Path);

        resolved.Should().Be(cards);
    }

    [Fact]
    public void Resolve_finds_the_content_directory_from_a_nested_root()
    {
        using var temporary = new TemporaryDirectory();
        var cards = CreateCardsDirectory(temporary.Path);
        var nested = Path.Combine(temporary.Path, "src", "app");
        Directory.CreateDirectory(nested);

        var resolved = CardCatalogPath.Resolve(null, nested);

        resolved.Should().Be(cards);
    }

    [Fact]
    public void Resolve_throws_when_the_directory_does_not_exist()
    {
        using var temporary = new TemporaryDirectory();

        var action = () => CardCatalogPath.Resolve(null, temporary.Path);

        action.Should().Throw<DirectoryNotFoundException>();
    }

    private static string CreateCardsDirectory(string root)
    {
        var cards = Path.Combine(root, "content", "cards");
        Directory.CreateDirectory(cards);
        return cards;
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"apocrifo-cards-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
