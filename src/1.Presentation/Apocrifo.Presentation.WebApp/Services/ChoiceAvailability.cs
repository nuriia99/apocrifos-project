using Apocrifo.Domain;
using Apocrifo.Presentation.Contracts;

namespace Apocrifo.Presentation.WebApp.Services;

public static class ChoiceAvailability
{
    public static bool IsAvailable(ChoiceResponse choice, GameStateResponse state)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(state);

        if (string.IsNullOrWhiteSpace(choice.Requires))
        {
            return true;
        }

        var gameState = new GameState(
            state.SceneId,
            new Dictionary<string, int>(state.Stats, StringComparer.Ordinal),
            new HashSet<string>(state.Flags, StringComparer.Ordinal),
            new HashSet<string>(state.Inventory, StringComparer.Ordinal),
            state.Turn);

        return Requirement.IsSatisfied(gameState, choice.Requires).IsSuccess;
    }
}
