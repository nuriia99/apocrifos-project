using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges;

internal enum StateChangePathKind
{
    Scene,
    Stat,
    Flag,
    Inventory
}

internal sealed record StateChangePath(StateChangePathKind Kind, string Key)
{
    public static OperationResult<StateChangePath> Parse(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return Failure("A path is required.");
        }

        if (path == "scene")
        {
            return OperationResult<StateChangePath>.Success(
                new StateChangePath(StateChangePathKind.Scene, string.Empty));
        }

        var separator = path.IndexOf('.');
        if (separator <= 0 || separator == path.Length - 1)
        {
            return Failure($"Path '{path}' must use the form 'kind.key'.");
        }

        var kind = path[..separator];
        var key = path[(separator + 1)..];

        return kind switch
        {
            "stats" => OperationResult<StateChangePath>.Success(
                new StateChangePath(StateChangePathKind.Stat, key)),
            "flags" => OperationResult<StateChangePath>.Success(
                new StateChangePath(StateChangePathKind.Flag, key)),
            "inventory" => OperationResult<StateChangePath>.Success(
                new StateChangePath(StateChangePathKind.Inventory, key)),
            _ => Failure($"Path '{path}' is not supported.")
        };
    }

    private static OperationResult<StateChangePath> Failure(string message)
    {
        return OperationResult<StateChangePath>.Failure(ErrorCodes.InvalidPath, message);
    }
}
