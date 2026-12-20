using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;
using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApi.Controllers;
using Apocrifo.Presentation.WebApi.Security;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class SessionsControllerTests
{
    [Fact]
    public async Task Start_sets_the_session_cookie_and_returns_the_card()
    {
        var fixture = CreateFixture();

        var result = await fixture.Controller.Start(TestContext.Current.CancellationToken);

        var created = result.Should().BeOfType<CreatedResult>().Subject;
        created.StatusCode.Should().Be(StatusCodes.Status201Created);
        created.Location.Should().Be("/api/sessions/current");

        var response = created.Value.Should().BeOfType<SessionResponse>().Subject;
        response.State.SceneId.Should().Be("acto1-01");
        response.Card.Id.Should().Be("acto1-01");

        var cookie = fixture.Http.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        cookie.Should().Contain($"{SessionCookie.Name}={FakeSessionTokenService.Token}");
        cookie.Should().Contain("httponly");
        cookie.Should().Contain("secure");
        cookie.Should().Contain("samesite=strict");
        cookie.Should().Contain("max-age=604800");

        var stored = await fixture.Sessions.GetAsync(
            fixture.Tokens.HashToken(FakeSessionTokenService.Token),
            TestContext.Current.CancellationToken);
        stored.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Start_returns_the_operation_failure()
    {
        var fixture = CreateFixture(cards: []);

        var result = await fixture.Controller.Start(TestContext.Current.CancellationToken);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        var failure = objectResult.Value.Should().BeOfType<OperationResult<SessionStarted>>().Subject;
        failure.Error!.Code.Should().Be(ErrorCodes.CardNotFound);
    }

    [Fact]
    public async Task GetCurrent_returns_the_session_from_the_cookie()
    {
        var fixture = CreateFixture();
        fixture.Sessions.Seed(
            fixture.Tokens.HashToken("token"),
            SessionTestData.State());
        fixture.Http.Request.Headers.Cookie = $"{SessionCookie.Name}=token";

        var result = await fixture.Controller.GetCurrent(TestContext.Current.CancellationToken);

        var response = result.Should().BeOfType<OkObjectResult>()
            .Subject.Value.Should().BeOfType<SessionResponse>().Subject;
        response.State.SceneId.Should().Be("acto1-01");
        response.Card.Title.Should().Be("Title");
    }

    [Fact]
    public async Task GetCurrent_without_cookie_returns_401_problem()
    {
        var fixture = CreateFixture();

        var result = await fixture.Controller.GetCurrent(TestContext.Current.CancellationToken);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        var problem = objectResult.Value.Should().BeOfType<ProblemDetails>().Subject;
        problem.Extensions["code"].Should().Be(ApiErrorCodes.SessionTokenMissing);
    }

    [Fact]
    public async Task GetCurrent_with_unknown_token_returns_session_not_found()
    {
        var fixture = CreateFixture();
        fixture.Http.Request.Headers.Cookie = $"{SessionCookie.Name}=missing";

        var result = await fixture.Controller.GetCurrent(TestContext.Current.CancellationToken);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        var failure = objectResult.Value.Should().BeOfType<OperationResult<SessionView>>().Subject;
        failure.Error!.Code.Should().Be(ErrorCodes.SessionNotFound);
    }

    [Fact]
    public async Task Play_applies_the_choice_and_returns_the_next_card()
    {
        var fixture = CreateFixture();
        fixture.Sessions.Seed(
            fixture.Tokens.HashToken("token"),
            SessionTestData.State());
        fixture.Http.Request.Headers.Cookie = $"{SessionCookie.Name}=token";

        var result = await fixture.Controller.Play(
            new PlayChoiceRequest("a"),
            TestContext.Current.CancellationToken);

        var response = result.Should().BeOfType<OkObjectResult>()
            .Subject.Value.Should().BeOfType<SessionResponse>().Subject;
        response.State.SceneId.Should().Be("acto1-02");
        response.State.Turn.Should().Be(2);
        response.Card.Id.Should().Be("acto1-02");
    }

    [Fact]
    public async Task Play_without_cookie_returns_401_problem()
    {
        var fixture = CreateFixture();

        var result = await fixture.Controller.Play(
            new PlayChoiceRequest("a"),
            TestContext.Current.CancellationToken);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task PlayFreeAction_returns_the_narration_and_the_updated_session()
    {
        var fixture = CreateFixture();
        fixture.Sessions.Seed(
            fixture.Tokens.HashToken("token"),
            SessionTestData.State());
        fixture.Http.Request.Headers.Cookie = $"{SessionCookie.Name}=token";
        fixture.Master.Enqueue(OperationResult<MasterResponse>.Success(
            new MasterResponse(
                "La puerta cede.",
                true,
                null,
                [SessionTestData.Change(StateChange.Inc, "stats.fatiga", 1)],
                [])));

        var result = await fixture.Controller.PlayFreeAction(
            new PlayFreeActionRequest("intento abrir la puerta"),
            TestContext.Current.CancellationToken);

        var response = result.Should().BeOfType<OkObjectResult>()
            .Subject.Value.Should().BeOfType<FreeActionResponse>().Subject;
        response.Narration.Should().Be("La puerta cede.");
        response.Accepted.Should().BeTrue();
        response.Citations.Should().BeEmpty();
        response.Session.State.Stats["fatiga"].Should().Be(1);
        response.Session.Card.Id.Should().Be("acto1-01");
    }

    [Fact]
    public async Task PlayFreeAction_without_cookie_returns_401_problem()
    {
        var fixture = CreateFixture();

        var result = await fixture.Controller.PlayFreeAction(
            new PlayFreeActionRequest("intento abrir la puerta"),
            TestContext.Current.CancellationToken);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Play_with_unknown_choice_returns_choice_not_found()
    {
        var fixture = CreateFixture();
        fixture.Sessions.Seed(
            fixture.Tokens.HashToken("token"),
            SessionTestData.State());
        fixture.Http.Request.Headers.Cookie = $"{SessionCookie.Name}=token";

        var result = await fixture.Controller.Play(
            new PlayChoiceRequest("missing"),
            TestContext.Current.CancellationToken);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        var failure = objectResult.Value.Should().BeOfType<OperationResult<SessionView>>().Subject;
        failure.Error!.Code.Should().Be(ErrorCodes.ChoiceNotFound);
    }

    private static ControllerFixture CreateFixture(Card[]? cards = null)
    {
        var sessions = new FakeSessionRepository();
        var tokens = new FakeSessionTokenService();
        var master = new FakeGameMaster();
        var catalog = new FakeCardCatalog(
            cards ?? [SessionTestData.ValidCard(), SessionTestData.NextCard()]);
        var controller = new SessionsController(
            new StartSessionHandler(catalog, sessions, tokens),
            new GetSessionHandler(catalog, sessions, tokens),
            new PlayChoiceHandler(catalog, sessions, tokens),
            new PlayFreeActionHandler(
                catalog,
                sessions,
                new FakeActionLogRepository(),
                tokens,
                master,
                new FakeCanonSearcher(),
                TimeProvider.System,
                NullLogger<PlayFreeActionHandler>.Instance),
            Options.Create(new GameSessionOptions()));

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        return new ControllerFixture(controller, sessions, tokens, httpContext, master);
    }

    private sealed record ControllerFixture(
        SessionsController Controller,
        FakeSessionRepository Sessions,
        FakeSessionTokenService Tokens,
        DefaultHttpContext Http,
        FakeGameMaster Master);
}
