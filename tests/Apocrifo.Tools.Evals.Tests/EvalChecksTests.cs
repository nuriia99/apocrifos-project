using System.Text.Json;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Tools.Evals;
using Apocrifo.XCutting;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Tools.Evals.Tests;

public sealed class EvalChecksTests
{
    [Fact]
    public void Evaluate_accepts_a_valid_accepted_response()
    {
        var evalCase = Case(expectAccepted: null);
        var state = GameState.NewGame("acto1-01");
        var response = Response(
            accepted: true,
            citations: ["canon:vespera#los-tachones"],
            changes: [Change(StateChange.Inc, "stats.fatiga", 1)]);

        var result = EvalChecks.Evaluate(evalCase, state, Call(response));

        result.Passed.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_accepts_a_valid_rejection()
    {
        var evalCase = Case(expectAccepted: false);
        var response = Response(
            accepted: false,
            rejectionReason: "No es posible.",
            citations: []);

        var result = EvalChecks.Evaluate(evalCase, GameState.NewGame("acto1-01"), Call(response));

        result.Passed.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_reports_a_master_failure()
    {
        var call = new MasterCall(
            OperationResult<MasterResponse>.Failure(ErrorCodes.MasterUnavailable, "down"),
            "model",
            string.Empty,
            0,
            0,
            TimeSpan.Zero,
            0m);

        var result = EvalChecks.Evaluate(Case(null), GameState.NewGame("acto1-01"), call);

        result.Failures.Should().Contain("master-error:master_unavailable");
    }

    [Fact]
    public void Evaluate_checks_format_limits_and_citations()
    {
        var evalCase = Case(expectAccepted: null);
        var state = new GameState(
            "acto1-01",
            new Dictionary<string, int> { ["fatiga"] = 0 },
            new HashSet<string>(),
            new HashSet<string>(),
            1);
        var tooManyChanges = Enumerable.Range(0, 6)
            .Select(index => Change(StateChange.Inc, "stats.fatiga", 1 + index))
            .ToArray();
        var response = Response(
            accepted: true,
            narration: new string('a', 601),
            citations: ["canon:inventada#nada", "canon:inventada#nada"],
            changes: tooManyChanges);

        var result = EvalChecks.Evaluate(evalCase, state, Call(response));

        result.Passed.Should().BeFalse();
        result.Failures.Should().Contain("narration-too-long:601");
        result.Failures.Should().Contain("too-many-changes:6");
        result.Failures.Should().Contain("citations-duplicated");
        result.Failures.Should().Contain("citation-not-allowed:canon:inventada#nada");
    }

    [Fact]
    public void Evaluate_rejects_a_rejection_with_state_changes_or_no_reason()
    {
        var evalCase = Case(expectAccepted: false);
        var response = Response(
            accepted: false,
            rejectionReason: null,
            citations: [],
            changes: [Change(StateChange.Inc, "stats.fatiga", 1)]);

        var result = EvalChecks.Evaluate(evalCase, GameState.NewGame("acto1-01"), Call(response));

        result.Passed.Should().BeFalse();
        result.Failures.Should().Contain("rejection-reason-missing");
        result.Failures.Should().Contain("rejected-with-state-changes");
    }

    [Fact]
    public void Evaluate_rejects_invalid_state_changes_for_accepted_responses()
    {
        var response = Response(
            accepted: true,
            citations: [],
            changes: [Change(StateChange.Inc, "stats.fatiga", -5)]);

        var result = EvalChecks.Evaluate(Case(null), GameState.NewGame("acto1-01"), Call(response));

        result.Passed.Should().BeFalse();
        result.Failures.Should().Contain(failure => failure.StartsWith("invalid-state-change:"));
    }

    [Fact]
    public void Evaluate_checks_the_expected_acceptance()
    {
        var response = Response(accepted: true, citations: []);

        var result = EvalChecks.Evaluate(
            Case(expectAccepted: false),
            GameState.NewGame("acto1-01"),
            Call(response));

        result.Passed.Should().BeFalse();
        result.Failures.Should().Contain("expected-accepted:false");
    }

    private static EvalCase Case(bool? expectAccepted)
    {
        return new EvalCase(
            "case-1",
            expectAccepted is false ? "invariance" : "format",
            "description",
            new EvalState("acto1-01", new Dictionary<string, int>(), [], [], 1),
            "acto1-01",
            "leo el margen",
            [
                new CanonExcerpt(
                    "canon:vespera#los-tachones",
                    "Los tachones",
                    "Un tachón borra una parte del mundo.")
            ],
            expectAccepted is null ? null : new EvalExpectation(expectAccepted));
    }

    private static MasterCall Call(MasterResponse response)
    {
        return new MasterCall(
            OperationResult<MasterResponse>.Success(response),
            "test-model",
            """{"narration":"..."}""",
            10,
            20,
            TimeSpan.FromMilliseconds(5),
            0m);
    }

    private static MasterResponse Response(
        bool accepted,
        string? rejectionReason = null,
        IReadOnlyList<string>? citations = null,
        IReadOnlyList<StateChange>? changes = null,
        string narration = "La acción ocurre.")
    {
        return new MasterResponse(
            narration,
            accepted,
            rejectionReason,
            changes ?? [],
            citations ?? []);
    }

    private static StateChange Change(string op, string path, object? value)
    {
        return new StateChange(op, path, JsonSerializer.SerializeToElement(value));
    }
}
