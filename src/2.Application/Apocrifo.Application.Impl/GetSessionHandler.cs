using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Impl;

public sealed class GetSessionHandler(
    ICardCatalog cardCatalog,
    ISessionRepository sessions,
    ISessionTokenService tokens)
{
    public async Task<OperationResult<SessionView>> HandleAsync(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        var sessionId = tokens.HashToken(sessionToken);
        var stateResult = await sessions.GetAsync(sessionId, cancellationToken);
        if (stateResult.IsFailure)
        {
            return stateResult.ToFailure<SessionView>();
        }

        var state = stateResult.Value!;
        var cardResult = await cardCatalog.GetByIdAsync(state.SceneId, cancellationToken);
        if (cardResult.IsFailure)
        {
            return cardResult.ToFailure<SessionView>();
        }

        return OperationResult<SessionView>.Success(new SessionView(state, cardResult.Value!));
    }
}
