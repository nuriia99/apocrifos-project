using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class EfSessionRepository(
    AppDbContext dbContext,
    IOptions<GameSessionOptions> sessionOptions,
    TimeProvider timeProvider) : ISessionRepository
{
    public async Task<OperationResult> SaveAsync(
        string sessionId,
        GameState state,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var record = await dbContext.Sessions
            .FirstOrDefaultAsync(candidate => candidate.Id == sessionId, cancellationToken);

        var stateJson = GameStateSerializer.Serialize(state);

        if (record is null)
        {
            dbContext.Sessions.Add(new SessionRecord
            {
                Id = sessionId,
                StateJson = stateJson,
                UpdatedAt = now,
                ExpiresAt = now.Add(sessionOptions.Value.Lifetime)
            });
        }
        else
        {
            record.StateJson = stateJson;
            record.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult<GameState>> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var record = await dbContext.Sessions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.Id == sessionId && candidate.ExpiresAt > now,
                cancellationToken);

        if (record is null)
        {
            return OperationResult<GameState>.Failure(
                ErrorCodes.SessionNotFound,
                "Session was not found.");
        }

        return GameStateSerializer.Deserialize(record.StateJson);
    }
}
