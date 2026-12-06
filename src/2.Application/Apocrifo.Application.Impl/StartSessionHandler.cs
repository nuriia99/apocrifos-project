using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class StartSessionHandler(
    ICardCatalog cardCatalog,
    ISessionRepository sessions,
    ISessionTokenService tokens)
{
    public const string DefaultStartCardId = "acto1-01";

    public async Task<OperationResult<SessionStarted>> HandleAsync(
        string startCardId,
        CancellationToken cancellationToken = default)
    {
        var cardResult = await cardCatalog.GetByIdAsync(startCardId, cancellationToken);
        if (cardResult.IsFailure)
        {
            return OperationResult<SessionStarted>.Failure(cardResult.Error!);
        }

        var card = cardResult.Value!;
        var validation = CardValidator.Validate(card);
        if (validation.IsFailure)
        {
            return OperationResult<SessionStarted>.Failure(validation.Error!);
        }

        var sessionToken = tokens.CreateToken();
        var sessionId = tokens.HashToken(sessionToken);
        var state = GameState.NewGame(card.Id);
        var save = await sessions.SaveAsync(sessionId, state, cancellationToken);
        if (save.IsFailure)
        {
            return OperationResult<SessionStarted>.Failure(save.Error!);
        }

        return OperationResult<SessionStarted>.Success(
            new SessionStarted(sessionToken, new SessionView(state, card)));
    }
}
