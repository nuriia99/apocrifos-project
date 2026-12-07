using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public interface IGameMaster
{
    Task<OperationResult<MasterResponse>> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default);
}
