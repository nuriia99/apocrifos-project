using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges.Handlers;

internal sealed class StatStateChangeHandler : IStateChangeHandler
{
    public bool CanHandle(StateChangePath path)
    {
        return path.Kind == StateChangePathKind.Stat;
    }

    public OperationResult Apply(
        GameStateDraft draft,
        StateChangePath path,
        StateChange change)
    {
        var amountResult = StateChangeValues.Int(change);
        if (amountResult.IsFailure)
        {
            return OperationResult.Failure(amountResult.Error!);
        }

        var amount = amountResult.Value;

        switch (change.Op)
        {
            case StateChange.Set:
                if (amount < 0)
                {
                    return StateChangeErrors.Invariant(
                        $"Stat '{path.Key}' cannot be negative.");
                }

                draft.Stats[path.Key] = amount;
                return OperationResult.Success();

            case StateChange.Inc:
                var next = draft.Stats.GetValueOrDefault(path.Key) + amount;
                if (next < 0)
                {
                    return StateChangeErrors.Invariant(
                        $"Stat '{path.Key}' cannot be negative.");
                }

                draft.Stats[path.Key] = next;
                return OperationResult.Success();

            default:
                return StateChangeErrors.InvalidOperation(change);
        }
    }
}
