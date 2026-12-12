namespace Apocrifo.Application.Contracts;

public interface IGameMaster
{
    Task<MasterCall> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default);
}
