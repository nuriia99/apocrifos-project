using System.Text.Json;

using Apocrifo.XCutting;

namespace Apocrifo.Domain;

public static class GameEngine
{
    private const int MaxChangesPerTurn = 5;

    public static OperationResult<GameState> ApplyChoice(
        GameState state,
        Card card,
        string choiceId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(card);

        var choices = card.Choices ?? [];
        var choice = choices.FirstOrDefault(candidate => candidate.Id == choiceId);
        if (choice is null)
        {
            return Failure(ErrorCodes.ChoiceNotFound, $"Choice '{choiceId}' was not found in card '{card.Id}'.");
        }

        var requirement = Requirement.IsSatisfied(state, choice.Requires);
        if (requirement.IsFailure)
        {
            return Failure(requirement.Error!);
        }

        var changes = card.EffectiveEffects.Concat(choice.EffectiveEffects).ToArray();
        if (changes.Length > MaxChangesPerTurn)
        {
            return Failure(
                ErrorCodes.TooManyChanges,
                $"A turn cannot apply more than {MaxChangesPerTurn} changes.");
        }

        var builder = new StateBuilder(state);
        foreach (var change in changes)
        {
            var result = builder.Apply(change);
            if (result.IsFailure)
            {
                return Failure(result.Error!);
            }
        }

        return OperationResult<GameState>.Success(builder.Build(state.Turn + 1));
    }

    private static OperationResult<GameState> Failure(string code, string message)
    {
        return OperationResult<GameState>.Failure(code, message);
    }

    private static OperationResult<GameState> Failure(OperationError error)
    {
        return OperationResult<GameState>.Failure(error);
    }

    private sealed class StateBuilder
    {
        private string _sceneId;
        private readonly Dictionary<string, int> _stats;
        private readonly HashSet<string> _flags;
        private readonly HashSet<string> _inventory;

        public StateBuilder(GameState state)
        {
            _sceneId = state.SceneId;
            _stats = new Dictionary<string, int>(state.Stats, StringComparer.Ordinal);
            _flags = new HashSet<string>(state.Flags, StringComparer.Ordinal);
            _inventory = new HashSet<string>(state.Inventory, StringComparer.Ordinal);
        }

        public OperationResult Apply(StateChange change)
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

            if (change.Path == "scene")
            {
                return ApplyScene(change);
            }

            var separator = change.Path.IndexOf('.');
            if (separator <= 0 || separator == change.Path.Length - 1)
            {
                return OperationResult.Failure(
                    ErrorCodes.InvalidPath,
                    $"Path '{change.Path}' must use the form 'kind:key'.");
            }

            var kind = change.Path[..separator];
            var key = change.Path[(separator + 1)..];

            return kind switch
            {
                "stats" => ApplyStat(change, key),
                "flags" => ApplySet(change, key, _flags),
                "inventory" => ApplySet(change, key, _inventory),
                _ => OperationResult.Failure(
                    ErrorCodes.InvalidPath,
                    $"Path '{change.Path}' is not supported.")
            };
        }

        public GameState Build(int turn)
        {
            return new GameState(_sceneId, _stats, _flags, _inventory, turn);
        }

        private OperationResult ApplyScene(StateChange change)
        {
            if (change.Op != StateChange.Set)
            {
                return InvalidOperation(change);
            }

            if (change.Value.ValueKind != JsonValueKind.String)
            {
                return InvalidValue(change);
            }

            var scene = change.Value.GetString();
            if (string.IsNullOrWhiteSpace(scene))
            {
                return InvalidValue(change);
            }

            _sceneId = scene;
            return OperationResult.Success();
        }

        private OperationResult ApplyStat(StateChange change, string key)
        {
            if (change.Value.ValueKind != JsonValueKind.Number
                || !change.Value.TryGetInt32(out var amount))
            {
                return OperationResult.Failure(
                    ErrorCodes.InvalidValue,
                    $"Stat '{key}' requires an integer value.");
            }

            switch (change.Op)
            {
                case StateChange.Set:
                    if (amount < 0)
                    {
                        return Invariant($"Stat '{key}' cannot be negative.");
                    }

                    _stats[key] = amount;
                    return OperationResult.Success();

                case StateChange.Inc:
                    var next = _stats.GetValueOrDefault(key) + amount;
                    if (next < 0)
                    {
                        return Invariant($"Stat '{key}' cannot be negative.");
                    }

                    _stats[key] = next;
                    return OperationResult.Success();

                default:
                    return InvalidOperation(change);
            }
        }

        private static OperationResult ApplySet(
            StateChange change,
            string key,
            HashSet<string> target)
        {
            switch (change.Op)
            {
                case StateChange.Add:
                    target.Add(key);
                    return OperationResult.Success();

                case StateChange.Remove:
                    target.Remove(key);
                    return OperationResult.Success();

                case StateChange.Set:
                    if (change.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    {
                        return InvalidValue(change);
                    }

                    if (change.Value.GetBoolean())
                    {
                        target.Add(key);
                    }
                    else
                    {
                        target.Remove(key);
                    }

                    return OperationResult.Success();

                default:
                    return InvalidOperation(change);
            }
        }

        private static OperationResult InvalidOperation(StateChange change)
        {
            return OperationResult.Failure(
                ErrorCodes.InvalidOperation,
                $"Operation '{change.Op}' is not valid for path '{change.Path}'.");
        }

        private static OperationResult InvalidValue(StateChange change)
        {
            return OperationResult.Failure(
                ErrorCodes.InvalidValue,
                $"Value is not valid for path '{change.Path}'.");
        }

        private static OperationResult Invariant(string message)
        {
            return OperationResult.Failure(ErrorCodes.InvariantViolated, message);
        }
    }
}
