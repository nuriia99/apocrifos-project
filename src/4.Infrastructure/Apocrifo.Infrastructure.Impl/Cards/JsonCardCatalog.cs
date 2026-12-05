using System.Text.Json;
using System.Text.Json.Serialization;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.Cards;

public sealed class JsonCardCatalog : ICardCatalog
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly IReadOnlyDictionary<string, Card> _cards;

    public JsonCardCatalog(string cardsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cardsDirectory);

        if (!Directory.Exists(cardsDirectory))
        {
            throw new DirectoryNotFoundException($"Cards directory '{cardsDirectory}' was not found.");
        }

        var cards = new Dictionary<string, Card>(StringComparer.Ordinal);
        var files = Directory
            .EnumerateFiles(cardsDirectory, "*.json", SearchOption.TopDirectoryOnly)
            .OrderBy(file => file, StringComparer.Ordinal);

        foreach (var file in files)
        {
            var card = Deserialize(file);
            var validation = CardValidator.Validate(card);
            if (validation.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Card file '{file}' is invalid: {validation.Error!.Message}");
            }

            if (!cards.TryAdd(card.Id, card))
            {
                throw new InvalidOperationException($"Duplicate card id '{card.Id}' in '{file}'.");
            }
        }

        _cards = cards;
    }

    public Task<OperationResult<Card>> GetByIdAsync(
        string cardId,
        CancellationToken cancellationToken = default)
    {
        return _cards.TryGetValue(cardId, out var card)
            ? Task.FromResult(OperationResult<Card>.Success(card))
            : Task.FromResult(OperationResult<Card>.Failure(
                ErrorCodes.CardNotFound,
                $"Card '{cardId}' was not found."));
    }

    private static Card Deserialize(string file)
    {
        try
        {
            var card = JsonSerializer.Deserialize<Card>(File.ReadAllText(file), SerializerOptions);
            return card ?? throw new InvalidOperationException($"Card file '{file}' is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"Card file '{file}' is not valid JSON.", exception);
        }
    }
}
