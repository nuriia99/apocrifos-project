namespace Apocrifo.Domain;

public sealed record GameState(
    string SceneId,
    IReadOnlyDictionary<string, int> Stats,
    IReadOnlySet<string> Flags,
    IReadOnlySet<string> Inventory,
    int Turn)
{
    public static GameState NewGame(string sceneId)
    {
        return new GameState(
            sceneId,
            new Dictionary<string, int>(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal),
            Turn: 1);
    }
}
