using Apocrifo.Application.Impl;
using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class PlayChoiceHandlerTests
{
    [Fact]
    public async Task HandleAsync_applies_and_saves_the_choice()
    {
        var sessions = new FakeSessionRepository();
        sessions.Seed("session", ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            sessions);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.SceneId.Should().Be("acto1-02");
        result.Value.Turn.Should().Be(2);

        var stored = await sessions.GetAsync(
            "session",
            TestContext.Current.CancellationToken);

        stored.Value!.SceneId.Should().Be("acto1-02");
    }

    [Fact]
    public async Task HandleAsync_returns_session_not_found()
    {
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            new FakeSessionRepository());

        var result = await handler.HandleAsync(
            "missing",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task HandleAsync_returns_card_not_found_for_the_scene()
    {
        var sessions = new FakeSessionRepository();
        sessions.Seed("session", ApplicationTestData.State("missing"));
        var handler = new PlayChoiceHandler(new FakeCardCatalog(), sessions);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardNotFound);
    }

    [Fact]
    public async Task HandleAsync_returns_locked_choice_without_saving()
    {
        var lockedCard = new Card(
            "acto1-01",
            1,
            CardType.Scene,
            "Title",
            "Body",
            [
                ApplicationTestData.Choice("a", "flag:llave"),
                ApplicationTestData.Choice("b")
            ]);

        var sessions = new FakeSessionRepository();
        sessions.Seed("session", ApplicationTestData.State());
        var handler = new PlayChoiceHandler(new FakeCardCatalog(lockedCard), sessions);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.ChoiceLocked);
        sessions.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_returns_invalid_card_without_saving()
    {
        var sessions = new FakeSessionRepository();
        sessions.Seed("session", ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.InvalidCard()),
            sessions);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
        sessions.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_propagates_save_failure()
    {
        var sessions = new FakeSessionRepository { FailSave = true };
        sessions.Seed("session", ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            sessions);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("save_failed");
    }
}
