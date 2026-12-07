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
            return OperationResult<GameState>.Failure(
                ErrorCodes.ChoiceNotFound,
                $"Choice '{choiceId}' was not found in card '{card.Id}'.");
        }

        var requirement = Requirement.IsSatisfied(state, choice.Requires);
        if (requirement.IsFailure)
        {
            return OperationResult<GameState>.Failure(requirement.Error!);
        }

        var changes = card.EffectiveEffects.Concat(choice.EffectiveEffects).ToArray();
        if (changes.Length > MaxChangesPerTurn)
        {
            return OperationResult<GameState>.Failure(
                ErrorCodes.TooManyChanges,
                $"A turn cannot apply more than {MaxChangesPerTurn} changes.");
        }

        return StateChangeApplier.Apply(state, changes, state.Turn + 1);
    }

    public static OperationResult<GameState> ApplyMasterChanges(
        GameState state,
        IReadOnlyList<StateChange> changes)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(changes);

        if (changes.Count > MaxChangesPerTurn)
        {
            return OperationResult<GameState>.Failure(
                ErrorCodes.TooManyChanges,
                $"A turn cannot apply more than {MaxChangesPerTurn} changes.");
        }

        return StateChangeApplier.Apply(state, changes, state.Turn + 1);
    }
}
