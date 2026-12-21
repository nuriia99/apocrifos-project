using System.Net;

using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class GameSessionStateTests
{
    [Fact]
    public async Task Start_and_play_update_the_session_and_the_log()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                "/api/sessions/current/actions" => ApiTestHarness.Json(
                    ApiTestHarness.Session("acto1-02", 2, "acto1-02")),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);

        await state.ResumeAsync(TestContext.Current.CancellationToken);

        state.Session!.Card.Id.Should().Be("acto1-01");
        state.Log.Should().ContainSingle().Which.Should().Be("Estás en: Title");
        state.IsBusy.Should().BeFalse();
        state.Error.Should().BeNull();

        await state.PlayAsync(
            new ChoiceResponse("a", "Abrir la puerta", null),
            TestContext.Current.CancellationToken);

        state.Session!.Card.Id.Should().Be("acto1-02");
        state.Log.Should().HaveCount(3);
        state.Log[1].Should().Be("Eliges: Abrir la puerta");
        state.Log[2].Should().Be("— Next");
    }

    [Fact]
    public async Task FreeAction_updates_the_session_and_the_log()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                "/api/sessions/current/free-action" => ApiTestHarness.Json(
                    ApiTestHarness.FreeAction(
                        "La puerta cede.",
                        true,
                        null,
                        ApiTestHarness.Session())),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);
        await state.ResumeAsync(TestContext.Current.CancellationToken);

        await state.FreeActionAsync(
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        state.Session!.Card.Id.Should().Be("acto1-01");
        state.Error.Should().BeNull();
        state.Log.Should().HaveCount(3);
        state.Log[1].Should().Be("Dices: intento abrir la puerta");
        state.Log[2].Should().Be("— La puerta cede.");
    }

    [Fact]
    public async Task FreeAction_adds_the_citations_to_the_log()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                "/api/sessions/current/free-action" => ApiTestHarness.Json(
                    ApiTestHarness.FreeAction(
                        "Un tachón borra una parte del mundo.",
                        true,
                        null,
                        ApiTestHarness.Session(),
                        ["canon:vespera#los-tachones"])),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);
        await state.ResumeAsync(TestContext.Current.CancellationToken);

        await state.FreeActionAsync(
            "qué es un tachón",
            TestContext.Current.CancellationToken);

        state.Log.Should().Contain("Fuentes: canon:vespera#los-tachones");
    }

    [Fact]
    public async Task FreeAction_rejection_sets_the_error()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                "/api/sessions/current/free-action" => ApiTestHarness.Json(
                    ApiTestHarness.FreeAction(
                        "El guardia no se deja sobornar.",
                        false,
                        "El guardia es incorruptible.",
                        ApiTestHarness.Session())),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);
        await state.ResumeAsync(TestContext.Current.CancellationToken);

        await state.FreeActionAsync(
            "intento sobornar al guardia",
            TestContext.Current.CancellationToken);

        state.Error.Should().Be("El guardia es incorruptible.");
        state.Session!.Card.Id.Should().Be("acto1-01");
    }

    [Fact]
    public async Task Free_action_quota_exhaustion_sets_the_message_and_keeps_the_session()
    {
        const string message = "Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.";
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                "/api/sessions/current/free-action" => ApiTestHarness.Json(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Detail = message,
                        Extensions = { ["code"] = "master_quota_exhausted" }
                    },
                    (HttpStatusCode)StatusCodes.Status429TooManyRequests),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);
        await state.ResumeAsync(TestContext.Current.CancellationToken);

        await state.FreeActionAsync(
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        state.Error.Should().Be(message);
        state.Session!.Card.Id.Should().Be("acto1-01");
        state.Log.Should().ContainSingle();
    }

    [Fact]
    public async Task Start_failure_sets_the_error_without_a_session()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status503ServiceUnavailable,
                        Detail = "No se pudo guardar la partida.",
                        Extensions = { ["code"] = "save_failed" }
                    },
                    HttpStatusCode.ServiceUnavailable),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);

        await state.ResumeAsync(TestContext.Current.CancellationToken);

        state.Session.Should().BeNull();
        state.Error.Should().Be("No se pudo guardar la partida.");
        state.IsBusy.Should().BeFalse();
    }

    [Fact]
    public async Task Play_failure_keeps_the_current_session()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                "/api/sessions/current/actions" => ApiTestHarness.Json(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Detail = "Esa opción está bloqueada.",
                        Extensions = { ["code"] = "choice_locked" }
                    },
                    HttpStatusCode.Conflict),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);
        await state.ResumeAsync(TestContext.Current.CancellationToken);

        await state.PlayAsync(
            new ChoiceResponse("a", "Abrir la puerta", "flag:llave"),
            TestContext.Current.CancellationToken);

        state.Session!.Card.Id.Should().Be("acto1-01");
        state.Error.Should().Be("Esa opción está bloqueada.");
        state.Log.Should().ContainSingle();
    }

    [Fact]
    public async Task Resume_without_active_session_keeps_the_intro_without_error()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/sessions/current" => ApiTestHarness.Json(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Detail = "No hay una sesión activa.",
                        Extensions = { ["code"] = "session_token_missing" }
                    },
                    HttpStatusCode.Unauthorized),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);

        await state.ResumeAsync(TestContext.Current.CancellationToken);

        state.Session.Should().BeNull();
        state.Error.Should().BeNull();
        state.Log.Should().BeEmpty();
    }

    [Fact]
    public async Task Resume_with_unknown_session_keeps_the_intro_without_error()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/sessions/current" => ApiTestHarness.Json(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status404NotFound,
                        Detail = "La sesión no existe.",
                        Extensions = { ["code"] = "session_not_found" }
                    },
                    HttpStatusCode.NotFound),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);

        await state.ResumeAsync(TestContext.Current.CancellationToken);

        state.Session.Should().BeNull();
        state.Error.Should().BeNull();
    }

    [Fact]
    public async Task Resume_with_api_failure_sets_the_error()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/sessions/current" => ApiTestHarness.Json(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status503ServiceUnavailable,
                        Detail = "No se pudo conectar con la API.",
                        Extensions = { ["code"] = "api_unavailable" }
                    },
                    HttpStatusCode.ServiceUnavailable),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);

        await state.ResumeAsync(TestContext.Current.CancellationToken);

        state.Session.Should().BeNull();
        state.Error.Should().Be("No se pudo conectar con la API.");
    }

    [Fact]
    public async Task Starting_a_new_game_clears_the_log()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current" => ApiTestHarness.Json(ApiTestHarness.Session()),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var state = new GameSessionState(client);
        await state.ResumeAsync(TestContext.Current.CancellationToken);

        await state.ResumeAsync(TestContext.Current.CancellationToken);

        state.Log.Should().ContainSingle().Which.Should().Be("Estás en: Title");
    }
}
