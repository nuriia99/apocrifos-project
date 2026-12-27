namespace Apocrifo.Domain;

public sealed record Choice(
    string Id,
    string Text,
    string? Requires = null,
    IReadOnlyList<StateChange>? Effects = null,
    string? Context = null)
{
    public IReadOnlyList<StateChange> EffectiveEffects => Effects ?? [];
}
