using Apocrifo.Domain;

namespace Apocrifo.Infrastructure.Impl.Persistence;

internal sealed record GameStateSnapshot(
    string SceneId,
    Dictionary<string, int> Stats,
    List<string> Flags,
    List<string> Inventory,
    int Turn)
{
    public static GameStateSnapshot From(GameState state)
    {
        return new GameStateSnapshot(
            state.SceneId,
            new Dictionary<string, int>(state.Stats, StringComparer.Ordinal),
            state.Flags.ToList(),
            state.Inventory.ToList(),
            state.Turn);
    }

    public GameState ToState()
    {
        return new GameState(
            SceneId,
            Stats,
            new HashSet<string>(Flags, StringComparer.Ordinal),
            new HashSet<string>(Inventory, StringComparer.Ordinal),
            Turn);
    }
}
