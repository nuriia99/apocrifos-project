using Apocrifo.XCutting;

namespace Apocrifo.Domain.RepositoryContracts;

public interface IActionLogRepository
{
    Task<OperationResult> AddAsync(
        ActionLogEntry entry,
        CancellationToken cancellationToken = default);
}
