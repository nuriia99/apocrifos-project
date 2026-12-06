using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class PlayChoiceHandler(
    ICardCatalog cardCatalog,
    ISessionRepository sessions,
    ISessionTokenService tokens)
{
    public async Task<OperationResult<SessionView>> HandleAsync(
        string sessionToken,
        string choiceId,
        CancellationToken cancellationToken = default)
    {
        var sessionId = tokens.HashToken(sessionToken);
        var stateResult = await sessions.GetAsync(sessionId, cancellationToken);
        if (stateResult.IsFailure)
        {
            return OperationResult<SessionView>.Failure(stateResult.Error!);
        }

        var state = stateResult.Value!;
        var cardResult = await cardCatalog.GetByIdAsync(state.SceneId, cancellationToken);
        if (cardResult.IsFailure)
        {
            return OperationResult<SessionView>.Failure(cardResult.Error!);
        }

        var card = cardResult.Value!;
        var validation = CardValidator.Validate(card);
        if (validation.IsFailure)
        {
            return OperationResult<SessionView>.Failure(validation.Error!);
        }

        var result = GameEngine.ApplyChoice(state, card, choiceId);
        if (result.IsFailure)
        {
            return OperationResult<SessionView>.Failure(result.Error!);
        }

        var nextState = result.Value!;
        var nextCardResult = await cardCatalog.GetByIdAsync(nextState.SceneId, cancellationToken);
        if (nextCardResult.IsFailure)
        {
            return OperationResult<SessionView>.Failure(nextCardResult.Error!);
        }

        var save = await sessions.SaveAsync(sessionId, nextState, cancellationToken);
        if (save.IsFailure)
        {
            return OperationResult<SessionView>.Failure(save.Error!);
        }

        return OperationResult<SessionView>.Success(
            new SessionView(nextState, nextCardResult.Value!));
    }
}
