using Apocrifo.Domain.StateChanges;
using Apocrifo.Domain.StateChanges.Handlers;
using Apocrifo.XCutting;

namespace Apocrifo.Domain;

internal static class StateChangeApplier
{
    private static readonly IStateChangeHandler[] Handlers =
    [
        new SceneStateChangeHandler(),
        new StatStateChangeHandler(),
        new FlagStateChangeHandler(),
        new InventoryStateChangeHandler()
    ];

    public static OperationResult<GameState> Apply(
        GameState state,
        IReadOnlyList<StateChange> changes,
        int nextTurn)
    {
        var draft = new GameStateDraft(state);

        foreach (var change in changes)
        {
            var result = ApplyChange(draft, change);
            if (result.IsFailure)
            {
                return OperationResult<GameState>.Failure(result.Error!);
            }
        }

        return OperationResult<GameState>.Success(draft.ToState(nextTurn));
    }

    private static OperationResult ApplyChange(GameStateDraft draft, StateChange change)
    {
        if (string.IsNullOrWhiteSpace(change.Op) || string.IsNullOrWhiteSpace(change.Path))
        {
            return OperationResult.Failure(
                ErrorCodes.InvalidPath,
                "Both operation and path are required.");
        }

        if (change.Op == StateChange.Move)
        {
            return OperationResult.Failure(
                ErrorCodes.UnsupportedOperation,
                "The 'move' operation is not supported yet.");
        }

        var pathResult = StateChangePath.Parse(change.Path);
        if (pathResult.IsFailure)
        {
            return OperationResult.Failure(pathResult.Error!);
        }

        var path = pathResult.Value!;
        var handler = Handlers.FirstOrDefault(candidate => candidate.CanHandle(path));
        if (handler is null)
        {
            return OperationResult.Failure(
                ErrorCodes.InvalidPath,
                $"Path '{change.Path}' is not supported.");
        }

        return handler.Apply(draft, path, change);
    }
}
