using System.Collections.Concurrent;

using Apocrifo.Domain;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.ActionLogs;

public sealed class InMemoryActionLogRepository : IActionLogRepository
{
    private readonly ConcurrentQueue<ActionLogEntry> _entries = new();

    public Task<OperationResult> AddAsync(
        ActionLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        _entries.Enqueue(entry);
        return Task.FromResult(OperationResult.Success());
    }
}
