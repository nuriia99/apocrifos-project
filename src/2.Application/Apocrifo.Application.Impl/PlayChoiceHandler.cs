using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class PlayChoiceHandler(
    ICardCatalog cardCatalog,
    ISessionRepository sessions)
{
    public async Task<OperationResult<GameState>> HandleAsync(
        string sessionId,
        string choiceId,
        CancellationToken cancellationToken = default)
    {
        var stateResult = await sessions.GetAsync(sessionId, cancellationToken);
        if (stateResult.IsFailure)
        {
            return OperationResult<GameState>.Failure(stateResult.Error!);
        }

        var state = stateResult.Value!;
        var cardResult = await cardCatalog.GetByIdAsync(state.SceneId, cancellationToken);
        if (cardResult.IsFailure)
        {
            return OperationResult<GameState>.Failure(cardResult.Error!);
        }

        var card = cardResult.Value!;
        var validation = CardValidator.Validate(card);
        if (validation.IsFailure)
        {
            return OperationResult<GameState>.Failure(validation.Error!);
        }

        var result = GameEngine.ApplyChoice(state, card, choiceId);
        if (result.IsFailure)
        {
            return result;
        }

        var save = await sessions.SaveAsync(sessionId, result.Value!, cancellationToken);
        if (save.IsFailure)
        {
            return OperationResult<GameState>.Failure(save.Error!);
        }

        return result;
    }
}
