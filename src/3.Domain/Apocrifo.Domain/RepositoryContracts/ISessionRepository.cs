using Apocrifo.XCutting;

namespace Apocrifo.Domain.RepositoryContracts;

public interface ISessionRepository
{
    Task<OperationResult> SaveAsync(
        string sessionId,
        GameState state,
        CancellationToken cancellationToken = default);

    Task<OperationResult<GameState>> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default);
}
