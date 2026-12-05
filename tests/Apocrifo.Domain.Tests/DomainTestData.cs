using System.Text.Json;

using Apocrifo.Domain;

namespace Apocrifo.Domain.Tests;

internal static class DomainTestData
{
    public static GameState State(
        string scene = "acto1-01",
        int turn = 1,
        string[]? flags = null,
        string[]? inventory = null,
        Dictionary<string, int>? stats = null)
    {
        return new GameState(
            scene,
            stats ?? new Dictionary<string, int>(StringComparer.Ordinal),
            new HashSet<string>(flags ?? [], StringComparer.Ordinal),
            new HashSet<string>(inventory ?? [], StringComparer.Ordinal),
            turn);
    }

    public static StateChange Change(string op, string path, object? value)
    {
        return new StateChange(op, path, JsonSerializer.SerializeToElement(value));
    }

    public static Choice Choice(
        string id,
        string? requires = null,
        params StateChange[] effects)
    {
        return new Choice(id, $"Choice {id}", requires, effects);
    }

    public static Card Card(params Choice[] choices)
    {
        return new Card("acto1-01", 1, CardType.Scene, "Title", "Body", choices);
    }

    public static Card CardWithEffects(
        IReadOnlyList<StateChange> effects,
        params Choice[] choices)
    {
        return new Card("acto1-01", 1, CardType.Scene, "Title", "Body", choices, effects);
    }
}
