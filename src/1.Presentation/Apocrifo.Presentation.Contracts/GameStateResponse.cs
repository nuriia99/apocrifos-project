namespace Apocrifo.Presentation.Contracts;

public sealed record GameStateResponse(
    string SceneId,
    IReadOnlyDictionary<string, int> Stats,
    IReadOnlyList<string> Flags,
    IReadOnlyList<string> Inventory,
    int Turn);
