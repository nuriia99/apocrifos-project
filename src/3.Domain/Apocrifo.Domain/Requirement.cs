using Apocrifo.XCutting;

namespace Apocrifo.Domain;

public static class Requirement
{
    public static OperationResult IsSatisfied(GameState state, string? requires)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (string.IsNullOrWhiteSpace(requires))
        {
            return OperationResult.Success();
        }

        var separator = requires.IndexOf(':');
        if (separator <= 0 || separator == requires.Length - 1)
        {
            return Invalid($"Requirement '{requires}' must use the form 'kind:key'.");
        }

        var kind = requires[..separator];
        var key = requires[(separator + 1)..];

        return kind switch
        {
            "flag" => state.Flags.Contains(key)
                ? OperationResult.Success()
                : OperationResult.Failure(ErrorCodes.ChoiceLocked, $"Flag '{key}' is required."),
            "item" => state.Inventory.Contains(key)
                ? OperationResult.Success()
                : OperationResult.Failure(ErrorCodes.ChoiceLocked, $"Item '{key}' is required."),
            _ => Invalid($"Requirement kind '{kind}' is not supported.")
        };
    }

    private static OperationResult Invalid(string message)
    {
        return OperationResult.Failure(ErrorCodes.InvalidRequirement, message);
    }
}
