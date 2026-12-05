using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Contracts;

public interface ICardCatalog
{
    Task<OperationResult<Card>> GetByIdAsync(
        string cardId,
        CancellationToken cancellationToken = default);
}
