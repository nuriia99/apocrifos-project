using Apocrifo.XCutting;

namespace Apocrifo.Domain.StateChanges;

internal interface IStateChangeHandler
{
    bool CanHandle(StateChangePath path);

    OperationResult Apply(
        GameStateDraft draft,
        StateChangePath path,
        StateChange change);
}
