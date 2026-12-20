using System.Text.Json;

using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class PlayFreeActionHandlerTests
{
    private static readonly DateTimeOffset LoggedAt =
        new(2026, 12, 12, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleAsync_applies_an_accepted_proposal()
    {
        var fixture = CreateFixture();
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", 1))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Master.Narration.Should().Be("La acción ocurre.");
        result.Value.Session.State.Stats["fatiga"].Should().Be(1);
        result.Value.Session.Card.Id.Should().Be("acto1-01");
        fixture.Master.Requests.Should().ContainSingle();
        fixture.Master.Requests[0].PlayerAction.Should().Be("intento abrir la puerta");
        fixture.Sessions.SaveCount.Should().Be(1);

        fixture.ActionLogs.Entries.Should().ContainSingle();
        var entry = fixture.ActionLogs.Entries[0];
        entry.SessionId.Should().Be("hash:session");
        entry.Turn.Should().Be(1);
        entry.CardId.Should().Be("acto1-01");
        entry.PlayerAction.Should().Be("intento abrir la puerta");
        entry.Model.Should().Be("fake-model");
        using var proposal = JsonDocument.Parse(entry.Proposal);
        proposal.RootElement.GetProperty("narration").GetString()
            .Should().Be("La acción ocurre.");
        entry.Verdict.Should().Be(ActionLogVerdict.Applied);
        entry.VerdictReason.Should().BeNull();
        entry.ErrorCode.Should().BeNull();
        entry.AttemptCount.Should().Be(1);
        entry.RetryReason.Should().BeNull();
        entry.Latency.Should().Be(TimeSpan.FromMilliseconds(5));
        entry.InputTokens.Should().Be(10);
        entry.OutputTokens.Should().Be(20);
        entry.CostUsd.Should().Be(0.01m);
        entry.CreatedAt.Should().Be(LoggedAt);
    }

    [Fact]
    public async Task HandleAsync_returns_a_rejection_without_saving()
    {
        var fixture = CreateFixture();
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(new MasterResponse(
            "El guardia no se deja sobornar.",
            false,
            "El guardia es incorruptible.",
            [],
            [])));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento sobornar al guardia",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Master.Accepted.Should().BeFalse();
        result.Value.Master.RejectionReason.Should().Be("El guardia es incorruptible.");
        result.Value.Session.State.Stats.Should().BeEmpty();
        fixture.Sessions.SaveCount.Should().Be(0);
        fixture.Master.Requests.Should().ContainSingle();

        var entry = fixture.ActionLogs.Entries.Should().ContainSingle().Which;
        entry.Verdict.Should().Be(ActionLogVerdict.Rejected);
        entry.VerdictReason.Should().Be("El guardia es incorruptible.");
        entry.ErrorCode.Should().BeNull();
        entry.AttemptCount.Should().Be(1);
    }

    [Fact]
    public async Task HandleAsync_retries_once_with_feedback()
    {
        var fixture = CreateFixture();
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", -5))));
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", 1))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Session.State.Stats["fatiga"].Should().Be(1);
        fixture.Master.Requests.Should().HaveCount(2);
        fixture.Master.Requests[1].Feedback.Should().NotBeNullOrWhiteSpace();
        fixture.Sessions.SaveCount.Should().Be(1);

        var entry = fixture.ActionLogs.Entries.Should().ContainSingle().Which;
        entry.Verdict.Should().Be(ActionLogVerdict.Applied);
        entry.AttemptCount.Should().Be(2);
        entry.RetryReason.Should().NotBeNullOrWhiteSpace();
        entry.ErrorCode.Should().BeNull();
        entry.Latency.Should().Be(TimeSpan.FromMilliseconds(10));
        entry.InputTokens.Should().Be(20);
        entry.OutputTokens.Should().Be(40);
        entry.CostUsd.Should().Be(0.02m);
    }

    [Fact]
    public async Task HandleAsync_degrades_after_the_retry_fails()
    {
        var fixture = CreateFixture();
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", -5))));
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", -2))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Master.Accepted.Should().BeFalse();
        result.Value.Master.RejectionReason.Should().Be("No es posible según el Canon.");
        result.Value.Session.State.Stats.Should().BeEmpty();
        fixture.Sessions.SaveCount.Should().Be(0);
        fixture.Master.Requests.Should().HaveCount(2);

        var entry = fixture.ActionLogs.Entries.Should().ContainSingle().Which;
        entry.Verdict.Should().Be(ActionLogVerdict.Degraded);
        entry.VerdictReason.Should().Be("No es posible según el Canon.");
        entry.ErrorCode.Should().NotBeNull();
        entry.AttemptCount.Should().Be(2);
        entry.RetryReason.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task HandleAsync_propagates_a_master_failure()
    {
        var fixture = CreateFixture();
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Failure(
            ErrorCodes.MasterUnavailable,
            "down"));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.MasterUnavailable);
        fixture.Sessions.SaveCount.Should().Be(0);

        var entry = fixture.ActionLogs.Entries.Should().ContainSingle().Which;
        entry.Verdict.Should().Be(ActionLogVerdict.Failed);
        entry.ErrorCode.Should().Be(ErrorCodes.MasterUnavailable);
        entry.VerdictReason.Should().Be("down");
        entry.AttemptCount.Should().Be(1);
        entry.Proposal.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_propagates_free_quota_exhaustion()
    {
        var fixture = CreateFixture();
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Failure(
            ErrorCodes.MasterQuotaExhausted,
            "Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde."));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.MasterQuotaExhausted);
        result.Error.Message.Should().Be("Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.");
        fixture.Sessions.SaveCount.Should().Be(0);

        var entry = fixture.ActionLogs.Entries.Should().ContainSingle().Which;
        entry.Verdict.Should().Be(ActionLogVerdict.Failed);
        entry.ErrorCode.Should().Be(ErrorCodes.MasterQuotaExhausted);
        entry.VerdictReason.Should().Be("Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.");
    }

    [Fact]
    public async Task HandleAsync_sends_canon_excerpts_and_filters_invented_citations()
    {
        var fixture = CreateFixture();
        var excerpt = new CanonSearchHit(
            new CanonChunk(
                "vespera#los-tachones",
                "vespera",
                "Los tachones",
                "Un tachón borra una parte del mundo."),
            0.9,
            VectorScore: 0.8,
            LexicalScore: 0.2);
        fixture.Searcher.Enqueue(
            OperationResult<IReadOnlyList<CanonSearchHit>>.Success([excerpt]));
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(new MasterResponse(
            "Un tachón borra parte del mundo.",
            false,
            "No es posible.",
            [],
            [
                "canon:vespera#los-tachones",
                "canon:inventada#nada",
                "canon:vespera#los-tachones"
            ])));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "qué es un tachón",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Master.Citations.Should().Equal("canon:vespera#los-tachones");
        fixture.Searcher.Queries.Should().ContainSingle()
            .Which.Should().Be("qué es un tachón");
        fixture.Master.Requests.Should().ContainSingle();
        fixture.Master.Requests[0].CanonExcerpts.Should().ContainSingle()
            .Which.Should().Be(new CanonExcerpt(
                "canon:vespera#los-tachones",
                "Los tachones",
                "Un tachón borra una parte del mundo."));
    }

    [Fact]
    public async Task HandleAsync_continues_without_canon_when_search_fails()
    {
        var fixture = CreateFixture();
        fixture.Searcher.Enqueue(
            OperationResult<IReadOnlyList<CanonSearchHit>>.Failure(
                ErrorCodes.CanonSearchFailed,
                "down"));
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(new MasterResponse(
            "La acción ocurre.",
            true,
            null,
            [],
            ["canon:inventada#nada"])));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Master.Citations.Should().BeEmpty();
        fixture.Master.Requests[0].CanonExcerpts.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_continues_without_canon_when_search_throws()
    {
        var fixture = CreateFixture();
        fixture.Searcher.Throw = true;
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", 1))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Master.Citations.Should().BeEmpty();
        fixture.Master.Requests[0].CanonExcerpts.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_returns_session_not_found()
    {
        var fixture = CreateFixture(seedSession: false);

        var result = await fixture.Handler.HandleAsync(
            "missing",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
        fixture.ActionLogs.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_logs_a_persistence_failure()
    {
        var fixture = CreateFixture();
        fixture.Sessions.FailSave = true;
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", 1))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("save_failed");

        var entry = fixture.ActionLogs.Entries.Should().ContainSingle().Which;
        entry.Verdict.Should().Be(ActionLogVerdict.Failed);
        entry.ErrorCode.Should().Be("save_failed");
        entry.VerdictReason.Should().Be("Save failed.");
    }

    [Fact]
    public async Task HandleAsync_returns_the_action_when_the_action_log_fails()
    {
        var fixture = CreateFixture();
        fixture.ActionLogs.Fail = true;
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", 1))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        fixture.ActionLogs.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_returns_the_action_when_the_action_log_throws()
    {
        var fixture = CreateFixture();
        fixture.ActionLogs.Throw = true;
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            Accepted(ApplicationTestData.Change(StateChange.Inc, "stats.fatiga", 1))));

        var result = await fixture.Handler.HandleAsync(
            "session",
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        fixture.ActionLogs.Entries.Should().BeEmpty();
    }

    private static MasterResponse Accepted(params StateChange[] changes)
    {
        return new MasterResponse(
            "La acción ocurre.",
            true,
            null,
            changes,
            []);
    }

    private static Fixture CreateFixture(bool seedSession = true)
    {
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        if (seedSession)
        {
            sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        }

        var master = new FakeGameMaster();
        var searcher = new FakeCanonSearcher();
        var actionLogs = new FakeActionLogRepository();
        var handler = new PlayFreeActionHandler(
            new FakeCardCatalog(
                ApplicationTestData.ValidCard(),
                ApplicationTestData.NextCard()),
            sessions,
            actionLogs,
            tokens,
            master,
            searcher,
            new FixedTimeProvider(LoggedAt),
            NullLogger<PlayFreeActionHandler>.Instance);

        return new Fixture(handler, sessions, master, actionLogs, searcher);
    }

    private sealed record Fixture(
        PlayFreeActionHandler Handler,
        FakeSessionRepository Sessions,
        FakeGameMaster Master,
        FakeActionLogRepository ActionLogs,
        FakeCanonSearcher Searcher);
}
