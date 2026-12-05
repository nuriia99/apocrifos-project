namespace Apocrifo.Domain.StateChanges;

internal sealed class GameStateDraft
{
    public GameStateDraft(GameState state)
    {
        SceneId = state.SceneId;
        Stats = new Dictionary<string, int>(state.Stats, StringComparer.Ordinal);
        Flags = new HashSet<string>(state.Flags, StringComparer.Ordinal);
        Inventory = new HashSet<string>(state.Inventory, StringComparer.Ordinal);
    }

    public string SceneId { get; set; }

    public Dictionary<string, int> Stats { get; }

    public HashSet<string> Flags { get; }

    public HashSet<string> Inventory { get; }

    public GameState ToState(int turn)
    {
        return new GameState(SceneId, Stats, Flags, Inventory, turn);
    }
}
