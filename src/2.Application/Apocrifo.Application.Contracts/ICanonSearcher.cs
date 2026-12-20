using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public interface ICanonSearcher
{
    Task<OperationResult<IReadOnlyList<CanonSearchHit>>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default);
}
