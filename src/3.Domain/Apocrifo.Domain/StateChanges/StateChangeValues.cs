using System.Text.Json;

using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges;

internal static class StateChangeValues
{
    public static OperationResult<string> String(StateChange change)
    {
        if (change.Value.ValueKind != JsonValueKind.String)
        {
            return Invalid<string>(change);
        }

        var value = change.Value.GetString();
        return string.IsNullOrWhiteSpace(value)
            ? Invalid<string>(change)
            : OperationResult<string>.Success(value);
    }

    public static OperationResult<int> Int(StateChange change)
    {
        if (change.Value.ValueKind != JsonValueKind.Number
            || !change.Value.TryGetInt32(out var value))
        {
            return Invalid<int>(change);
        }

        return OperationResult<int>.Success(value);
    }

    public static OperationResult<bool> Bool(StateChange change)
    {
        if (change.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return Invalid<bool>(change);
        }

        return OperationResult<bool>.Success(change.Value.GetBoolean());
    }

    private static OperationResult<T> Invalid<T>(StateChange change)
    {
        return OperationResult<T>.Failure(
            ErrorCodes.InvalidValue,
            $"Value is not valid for path '{change.Path}'.");
    }
}
