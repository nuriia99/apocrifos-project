using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class PlayFreeActionHandlerTests
{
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
        var handler = new PlayFreeActionHandler(
            new FakeCardCatalog(
                ApplicationTestData.ValidCard(),
                ApplicationTestData.NextCard()),
            sessions,
            tokens,
            master);

        return new Fixture(handler, sessions, master);
    }

    private sealed record Fixture(
        PlayFreeActionHandler Handler,
        FakeSessionRepository Sessions,
        FakeGameMaster Master);
}
