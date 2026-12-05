namespace Apocrifo.Domain;

public sealed record Card(
    string Id,
    int Act,
    CardType Type,
    string Title,
    string Body,
    IReadOnlyList<Choice> Choices,
    IReadOnlyList<StateChange>? Effects = null)
{
    public IReadOnlyList<StateChange> EffectiveEffects => Effects ?? [];
}
