namespace Apocrifo.Domain.StateChanges.Handlers;

internal sealed class InventoryStateChangeHandler : CollectionStateChangeHandler
{
    public override bool CanHandle(StateChangePath path)
    {
        return path.Kind == StateChangePathKind.Inventory;
    }

    protected override HashSet<string> GetTarget(GameStateDraft draft)
    {
        return draft.Inventory;
    }
}
