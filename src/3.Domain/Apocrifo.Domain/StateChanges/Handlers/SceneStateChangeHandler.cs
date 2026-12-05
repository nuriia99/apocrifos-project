using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges.Handlers;

internal sealed class SceneStateChangeHandler : IStateChangeHandler
{
    public bool CanHandle(StateChangePath path)
    {
        return path.Kind == StateChangePathKind.Scene;
    }

    public OperationResult Apply(
        GameStateDraft draft,
        StateChangePath path,
        StateChange change)
    {
        if (change.Op != StateChange.Set)
        {
            return StateChangeErrors.InvalidOperation(change);
        }

        var scene = StateChangeValues.String(change);
        if (scene.IsFailure)
        {
            return OperationResult.Failure(scene.Error!);
        }

        draft.SceneId = scene.Value!;
        return OperationResult.Success();
    }
}
