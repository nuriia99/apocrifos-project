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
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard(), ApplicationTestData.NextCard()),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.State.SceneId.Should().Be("acto1-02");
        result.Value.State.Turn.Should().Be(2);
        result.Value.Card.Id.Should().Be("acto1-02");

        var stored = await sessions.GetAsync(
            tokens.HashToken("session"),
            TestContext.Current.CancellationToken);

        stored.Value!.SceneId.Should().Be("acto1-02");
    }

    [Fact]
    public async Task HandleAsync_returns_session_not_found()
    {
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard(), ApplicationTestData.NextCard()),
            new FakeSessionRepository(),
            new FakeSessionTokenService());

        var result = await handler.HandleAsync(
            "missing",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task HandleAsync_returns_card_not_found_for_the_scene()
    {
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State("missing"));
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard(), ApplicationTestData.NextCard()),
            sessions,
            tokens);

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

        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(lockedCard),
            sessions,
            tokens);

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
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.InvalidCard()),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
        sessions.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_returns_missing_next_card_without_saving()
    {
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardNotFound);
        sessions.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_propagates_save_failure()
    {
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository { FailSave = true };
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        var handler = new PlayChoiceHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard(), ApplicationTestData.NextCard()),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            "session",
            "a",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("save_failed");
    }
}
