using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public interface ICanonSource
{
    Task<OperationResult<IReadOnlyList<CanonDocument>>> LoadAsync(
        CancellationToken cancellationToken = default);
}
