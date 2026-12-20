using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public interface ICanonChunkStore
{
    Task<OperationResult> ReplaceAsync(
        IReadOnlyList<EmbeddedCanonChunk> chunks,
        CancellationToken cancellationToken = default);
}
