namespace Apocrifo.Domain.StateChanges.Handlers;

internal sealed class FlagStateChangeHandler : CollectionStateChangeHandler
{
    public override bool CanHandle(StateChangePath path)
    {
        return path.Kind == StateChangePathKind.Flag;
    }

    protected override HashSet<string> GetTarget(GameStateDraft draft)
    {
        return draft.Flags;
    }
}
