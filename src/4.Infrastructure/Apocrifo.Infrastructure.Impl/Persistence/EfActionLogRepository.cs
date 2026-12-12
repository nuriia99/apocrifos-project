using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.Persistence;

public sealed class EfActionLogRepository(AppDbContext dbContext) : IActionLogRepository
{
    public async Task<OperationResult> AddAsync(
        ActionLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        dbContext.ActionLogs.Add(ActionLogRecord.From(entry));
        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
