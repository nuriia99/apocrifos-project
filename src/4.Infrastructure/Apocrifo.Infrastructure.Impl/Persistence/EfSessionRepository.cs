using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

using Microsoft.EntityFrameworkCore;

namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class EfSessionRepository(AppDbContext dbContext) : ISessionRepository
{
    public async Task<OperationResult> SaveAsync(
        string sessionId,
        GameState state,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Sessions
            .FirstOrDefaultAsync(candidate => candidate.Id == sessionId, cancellationToken);

        var stateJson = GameStateSerializer.Serialize(state);

        if (record is null)
        {
            dbContext.Sessions.Add(new SessionRecord
            {
                Id = sessionId,
                StateJson = stateJson,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            record.StateJson = stateJson;
            record.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult<GameState>> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Sessions
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == sessionId, cancellationToken);

        if (record is null)
        {
            return OperationResult<GameState>.Failure(
                ErrorCodes.SessionNotFound,
                $"Session '{sessionId}' was not found.");
        }

        return GameStateSerializer.Deserialize(record.StateJson);
    }
}
