using System.Collections.Concurrent;

using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.Sessions;

public sealed class InMemorySessionRepository : ISessionRepository
{
    private readonly ConcurrentDictionary<string, GameState> _sessions =
        new(StringComparer.Ordinal);

    public Task<OperationResult> SaveAsync(
        string sessionId,
        GameState state,
        CancellationToken cancellationToken = default)
    {
        _sessions[sessionId] = state;
        return Task.FromResult(OperationResult.Success());
    }

    public Task<OperationResult<GameState>> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        return _sessions.TryGetValue(sessionId, out var state)
            ? Task.FromResult(OperationResult<GameState>.Success(state))
            : Task.FromResult(OperationResult<GameState>.Failure(
                ErrorCodes.SessionNotFound,
                $"Session '{sessionId}' was not found."));
    }
}
