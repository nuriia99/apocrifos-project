using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class PlayFreeActionHandler(
    ICardCatalog cardCatalog,
    ISessionRepository sessions,
    ISessionTokenService tokens,
    IGameMaster gameMaster)
{
    public async Task<OperationResult<FreeActionResult>> HandleAsync(
        string sessionToken,
        string playerAction,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playerAction);

        var sessionId = tokens.HashToken(sessionToken);
        var stateResult = await sessions.GetAsync(sessionId, cancellationToken);
        if (stateResult.IsFailure)
        {
            return stateResult.ToFailure<FreeActionResult>();
        }

        var state = stateResult.Value!;
        var cardResult = await cardCatalog.GetByIdAsync(state.SceneId, cancellationToken);
        if (cardResult.IsFailure)
        {
            return cardResult.ToFailure<FreeActionResult>();
        }

        var card = cardResult.Value!;
        var request = new MasterRequest(state, card, playerAction);

        var first = await gameMaster.RespondAsync(request, cancellationToken);
        if (first.IsFailure)
        {
            return first.ToFailure<FreeActionResult>();
        }

        var response = first.Value!;
        if (!response.Accepted)
        {
            return Success(response, state, card);
        }

        var applied = Apply(state, response);
        if (applied.IsFailure)
        {
            var retryRequest = request with { Feedback = applied.Error!.Message };
            var retry = await gameMaster.RespondAsync(retryRequest, cancellationToken);
            if (retry.IsFailure)
            {
                return retry.ToFailure<FreeActionResult>();
            }

            response = retry.Value!;
            if (!response.Accepted)
            {
                return Success(response, state, card);
            }

            applied = Apply(state, response);
            if (applied.IsFailure)
            {
                return Success(Degraded(), state, card);
            }
        }

        var nextState = applied.Value!;
        var save = await sessions.SaveAsync(sessionId, nextState, cancellationToken);
        if (save.IsFailure)
        {
            return save.ToFailure<FreeActionResult>();
        }

        var nextCard = await cardCatalog.GetByIdAsync(nextState.SceneId, cancellationToken);
        if (nextCard.IsFailure)
        {
            return nextCard.ToFailure<FreeActionResult>();
        }

        return Success(response, nextState, nextCard.Value!);
    }

    private static OperationResult<GameState> Apply(GameState state, MasterResponse response)
    {
        if (response.StateChanges is null)
        {
            return OperationResult<GameState>.Failure(
                ErrorCodes.MasterInvalidResponse,
                "El Máster no devolvió cambios.");
        }

        return GameEngine.ApplyMasterChanges(state, response.StateChanges);
    }

    private static OperationResult<FreeActionResult> Success(
        MasterResponse master,
        GameState state,
        Card card)
    {
        return OperationResult<FreeActionResult>.Success(
            new FreeActionResult(master, new SessionView(state, card)));
    }

    private static MasterResponse Degraded()
    {
        return new MasterResponse(
            "El mundo no cede a esa acción. Lo escrito resiste; busca otra forma.",
            false,
            "No es posible según el Canon.",
            [],
            []);
    }

}
