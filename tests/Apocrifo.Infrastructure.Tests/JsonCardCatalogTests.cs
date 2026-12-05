using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Cards;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class JsonCardCatalogTests : IDisposable
{
    private const string ValidCard = """
        {
          "id": "acto1-01",
          "act": 1,
          "type": "scene",
          "title": "Title",
          "body": "Body",
          "choices": [
            { "id": "a", "text": "A", "requires": null, "effects": [] },
            { "id": "b", "text": "B", "requires": null, "effects": [] }
          ]
        }
        """;

    private const string InvalidCard = """
        {
          "id": "acto1-01",
          "act": 1,
          "type": "scene",
          "title": "Title",
          "body": "Body",
          "choices": [
            { "id": "a", "text": "A", "requires": null, "effects": [] }
          ]
        }
        """;

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "apocrifo-cards-" + Guid.NewGuid().ToString("N"));

    public JsonCardCatalogTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public async Task Loads_a_card_by_id()
    {
        WriteCard("acto1-01", ValidCard);
        var catalog = new JsonCardCatalog(_directory);

        var result = await catalog.GetByIdAsync(
            "acto1-01",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be("acto1-01");
        result.Value.Type.Should().Be(CardType.Scene);
    }

    [Fact]
    public async Task Missing_card_returns_card_not_found()
    {
        WriteCard("acto1-01", ValidCard);
        var catalog = new JsonCardCatalog(_directory);

        var result = await catalog.GetByIdAsync(
            "missing",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardNotFound);
    }

    [Fact]
    public void Invalid_card_throws()
    {
        WriteCard("acto1-01", InvalidCard);

        var action = () => new JsonCardCatalog(_directory);

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Duplicate_ids_throw()
    {
        WriteCard("one", ValidCard);
        WriteCard("two", ValidCard);

        var action = () => new JsonCardCatalog(_directory);

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Malformed_json_throws()
    {
        WriteCard("broken", "not json");

        var action = () => new JsonCardCatalog(_directory);

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Missing_directory_throws()
    {
        var missing = Path.Combine(_directory, "missing");

        var action = () => new JsonCardCatalog(missing);

        action.Should().Throw<DirectoryNotFoundException>();
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private void WriteCard(string name, string json)
    {
        File.WriteAllText(Path.Combine(_directory, $"{name}.json"), json);
    }
}
