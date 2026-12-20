using Apocrifo.Application.Contracts;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class EmptyCanonSearcher : ICanonSearcher
{
    public Task<OperationResult<IReadOnlyList<CanonSearchHit>>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            OperationResult<IReadOnlyList<CanonSearchHit>>.Success([]));
    }
}
