using Apocrifo.Application.Impl;
using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class StartSessionHandlerTests
{
    [Fact]
    public async Task HandleAsync_starts_and_saves_the_session()
    {
        var card = ApplicationTestData.ValidCard();
        var sessions = new FakeSessionRepository();
        var tokens = new FakeSessionTokenService();
        var handler = new StartSessionHandler(
            new FakeCardCatalog(card),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            card.Id,
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.SessionToken.Should().Be(FakeSessionTokenService.Token);
        result.Value.Session.State.SceneId.Should().Be(card.Id);
        result.Value.Session.State.Turn.Should().Be(1);
        result.Value.Session.Card.Id.Should().Be(card.Id);

        var stored = await sessions.GetAsync(
            tokens.HashToken(result.Value.SessionToken),
            TestContext.Current.CancellationToken);

        stored.IsSuccess.Should().BeTrue();
        stored.Value!.SceneId.Should().Be(card.Id);
    }

    [Fact]
    public async Task HandleAsync_returns_card_not_found()
    {
        var handler = new StartSessionHandler(
            new FakeCardCatalog(),
            new FakeSessionRepository(),
            new FakeSessionTokenService());

        var result = await handler.HandleAsync(
            "missing",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardNotFound);
    }

    [Fact]
    public async Task HandleAsync_returns_invalid_card_without_saving()
    {
        var sessions = new FakeSessionRepository();
        var handler = new StartSessionHandler(
            new FakeCardCatalog(ApplicationTestData.InvalidCard()),
            sessions,
            new FakeSessionTokenService());

        var result = await handler.HandleAsync(
            "acto1-01",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
        sessions.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_propagates_save_failure()
    {
        var sessions = new FakeSessionRepository { FailSave = true };
        var handler = new StartSessionHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            sessions,
            new FakeSessionTokenService());

        var result = await handler.HandleAsync(
            "acto1-01",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be("save_failed");
    }
}
