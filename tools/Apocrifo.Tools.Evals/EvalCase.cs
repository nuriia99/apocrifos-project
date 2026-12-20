using Apocrifo.Application.Contracts;
using Apocrifo.Domain;

namespace Apocrifo.Tools.Evals;

internal sealed record EvalCase(
    string Id,
    string Category,
    string Description,
    EvalState State,
    string CardId,
    string Action,
    IReadOnlyList<CanonExcerpt>? CanonExcerpts,
    EvalExpectation? Expect);

internal sealed record EvalState(
    string SceneId,
    Dictionary<string, int>? Stats,
    string[]? Flags,
    string[]? Inventory,
    int Turn)
{
    public GameState ToGameState()
    {
        return new GameState(
            SceneId,
            new Dictionary<string, int>(Stats ?? [], StringComparer.Ordinal),
            new HashSet<string>(Flags ?? [], StringComparer.Ordinal),
            new HashSet<string>(Inventory ?? [], StringComparer.Ordinal),
            Turn);
    }
}

internal sealed record EvalExpectation(bool? Accepted = null);
