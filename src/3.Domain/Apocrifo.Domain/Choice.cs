namespace Apocrifo.Domain;

public sealed record Choice(
    string Id,
    string Text,
    string? Requires = null,
    IReadOnlyList<StateChange>? Effects = null)
{
    public IReadOnlyList<StateChange> EffectiveEffects => Effects ?? [];
}
