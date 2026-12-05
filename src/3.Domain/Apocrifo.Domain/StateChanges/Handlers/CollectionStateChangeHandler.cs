using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges.Handlers;

internal abstract class CollectionStateChangeHandler : IStateChangeHandler
{
    public abstract bool CanHandle(StateChangePath path);

    protected abstract HashSet<string> GetTarget(GameStateDraft draft);

    public OperationResult Apply(
        GameStateDraft draft,
        StateChangePath path,
        StateChange change)
    {
        var target = GetTarget(draft);

        switch (change.Op)
        {
            case StateChange.Add:
                target.Add(path.Key);
                return OperationResult.Success();

            case StateChange.Remove:
                target.Remove(path.Key);
                return OperationResult.Success();

            case StateChange.Set:
                var value = StateChangeValues.Bool(change);
                if (value.IsFailure)
                {
                    return OperationResult.Failure(value.Error!);
                }

                if (value.Value)
                {
                    target.Add(path.Key);
                }
                else
                {
                    target.Remove(path.Key);
                }

                return OperationResult.Success();

            default:
                return StateChangeErrors.InvalidOperation(change);
        }
    }
}
