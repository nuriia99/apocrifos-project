using Apocrifo.Application.Impl;
using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class GetSessionHandlerTests
{
    [Fact]
    public async Task HandleAsync_returns_state_and_current_card()
    {
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State());
        var handler = new GetSessionHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            "session",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.State.SceneId.Should().Be("acto1-01");
        result.Value.Card.Id.Should().Be("acto1-01");
    }

    [Fact]
    public async Task HandleAsync_returns_session_not_found()
    {
        var handler = new GetSessionHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            new FakeSessionRepository(),
            new FakeSessionTokenService());

        var result = await handler.HandleAsync(
            "missing",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task HandleAsync_returns_card_not_found_for_the_scene()
    {
        var tokens = new FakeSessionTokenService();
        var sessions = new FakeSessionRepository();
        sessions.Seed(tokens.HashToken("session"), ApplicationTestData.State("missing"));
        var handler = new GetSessionHandler(
            new FakeCardCatalog(ApplicationTestData.ValidCard()),
            sessions,
            tokens);

        var result = await handler.HandleAsync(
            "session",
            TestContext.Current.CancellationToken);

        result.Error!.Code.Should().Be(ErrorCodes.CardNotFound);
    }
}
