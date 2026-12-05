using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges;

internal static class StateChangeErrors
{
    public static OperationResult InvalidOperation(StateChange change)
    {
        return OperationResult.Failure(
            ErrorCodes.InvalidOperation,
            $"Operation '{change.Op}' is not valid for path '{change.Path}'.");
    }

    public static OperationResult Invariant(string message)
    {
        return OperationResult.Failure(ErrorCodes.InvariantViolated, message);
    }
}
