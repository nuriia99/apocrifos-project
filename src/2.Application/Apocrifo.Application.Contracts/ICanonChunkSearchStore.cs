using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public interface ICanonChunkSearchStore
{
    Task<OperationResult<CanonSearchCandidates>> FindCandidatesAsync(
        ReadOnlyMemory<float> queryEmbedding,
        string query,
        int candidateCount,
        CancellationToken cancellationToken = default);
}
