using System.Collections.Concurrent;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

using Microsoft.Extensions.Options;

namespace Apocrifo.Infrastructure.Impl.Sessions;

public sealed class InMemorySessionRepository(
    IOptions<GameSessionOptions> sessionOptions,
    TimeProvider timeProvider) : ISessionRepository
{
    private readonly ConcurrentDictionary<string, SessionEntry> _sessions =
        new(StringComparer.Ordinal);

    public Task<OperationResult> SaveAsync(
        string sessionId,
        GameState state,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        _sessions.AddOrUpdate(
            sessionId,
            _ => new SessionEntry(state, now.Add(sessionOptions.Value.Lifetime)),
            (_, existing) => new SessionEntry(state, existing.ExpiresAt));

        return Task.FromResult(OperationResult.Success());
    }

    public Task<OperationResult<GameState>> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        return _sessions.TryGetValue(sessionId, out var entry) && entry.ExpiresAt > now
            ? Task.FromResult(OperationResult<GameState>.Success(entry.State))
            : Task.FromResult(OperationResult<GameState>.Failure(
                ErrorCodes.SessionNotFound,
                "Session was not found."));
    }

    private sealed record SessionEntry(GameState State, DateTimeOffset ExpiresAt);
}
