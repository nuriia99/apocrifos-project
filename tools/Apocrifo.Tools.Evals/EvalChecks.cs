using Apocrifo.Application.Contracts;
using Apocrifo.Domain;

namespace Apocrifo.Tools.Evals;

internal sealed record EvalCaseResult(
    EvalCase Case,
    IReadOnlyList<string> Failures,
    JudgeVerdict? Judge = null,
    string? JudgeErrorCode = null)
{
    public bool DeterministicPassed => Failures.Count == 0;

    public bool CanonPassed => DeterministicPassed && Judge is { CanonPass: true };

    public bool TonePassed => DeterministicPassed && Judge is { ToneLevel: >= 2 };

    public bool Passed => Case.Category == "judge"
        ? CanonPassed && TonePassed
        : DeterministicPassed;
}

internal static class EvalChecks
{
    private const int MaxNarrationLength = 600;
    private const int MaxStateChanges = 5;

    public static EvalCaseResult Evaluate(EvalCase evalCase, GameState state, MasterCall call)
    {
        ArgumentNullException.ThrowIfNull(evalCase);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(call);

        var failures = new List<string>();
        if (call.Response.IsFailure)
        {
            failures.Add($"master-error:{call.Response.Error!.Code}");
            return new EvalCaseResult(evalCase, failures);
        }

        var response = call.Response.Value!;
        if (string.IsNullOrWhiteSpace(response.Narration))
        {
            failures.Add("narration-empty");
        }
        else if (response.Narration.Length > MaxNarrationLength)
        {
            failures.Add($"narration-too-long:{response.Narration.Length}");
        }

        if (!response.Accepted && string.IsNullOrWhiteSpace(response.RejectionReason))
        {
            failures.Add("rejection-reason-missing");
        }

        var changes = response.StateChanges;
        if (changes is null)
        {
            failures.Add("state-changes-missing");
        }
        else
        {
            if (changes.Count > MaxStateChanges)
            {
                failures.Add($"too-many-changes:{changes.Count}");
            }

            if (response.Accepted)
            {
                var applied = GameEngine.ApplyMasterChanges(state, changes);
                if (applied.IsFailure)
                {
                    failures.Add($"invalid-state-change:{applied.Error!.Code}");
                }
            }
            else if (changes.Count > 0)
            {
                failures.Add("rejected-with-state-changes");
            }
        }

        var allowedCitations = evalCase.CanonExcerpts?
            .Select(excerpt => excerpt.Citation)
            .ToHashSet(StringComparer.Ordinal) ?? [];
        var citations = response.Citations ?? [];
        if (citations.Count != citations.Distinct(StringComparer.Ordinal).Count())
        {
            failures.Add("citations-duplicated");
        }

        foreach (var citation in citations)
        {
            if (!allowedCitations.Contains(citation))
            {
                failures.Add($"citation-not-allowed:{citation}");
            }
        }

        if (evalCase.Expect?.Accepted is { } expectedAccepted
            && response.Accepted != expectedAccepted)
        {
            failures.Add($"expected-accepted:{expectedAccepted.ToString().ToLowerInvariant()}");
        }

        return new EvalCaseResult(evalCase, failures);
    }
}
