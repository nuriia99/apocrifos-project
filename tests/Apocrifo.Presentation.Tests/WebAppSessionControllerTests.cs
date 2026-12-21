using System.Net;

using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApp.Controllers;
using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class WebAppSessionControllerTests
{
    [Fact]
    public async Task Start_sets_the_webapp_cookie_and_redirects_home()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions" => ApiTestHarness.Json(ApiTestHarness.Session()),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var jar = CreateJar();
        jar.SeedSession("api-token");
        var controller = CreateController(client, jar, scheme: "https");

        var result = await controller.Start(TestContext.Current.CancellationToken);

        result.Should().BeOfType<RedirectResult>().Which.Url.Should().Be("/");
        var cookie = controller.HttpContext.Response.Headers.SetCookie
            .ToString()
            .ToLowerInvariant();
        cookie.Should().Contain($"{WebAppSessionCookie.Name}=api-token");
        cookie.Should().Contain("httponly");
        cookie.Should().Contain("secure");
        cookie.Should().Contain("samesite=strict");
        cookie.Should().Contain("max-age=604800");
    }

    [Fact]
    public async Task Start_redirects_with_error_when_the_api_fails()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions" => ApiTestHarness.Json(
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
        var jar = CreateJar();
        var controller = CreateController(client, jar);

        var result = await controller.Start(TestContext.Current.CancellationToken);

        result.Should().BeOfType<RedirectResult>()
            .Which.Url.Should().StartWith("/?startError=");
        controller.HttpContext.Response.Headers.SetCookie.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task Start_redirects_with_error_when_the_api_does_not_set_a_token()
    {
        var client = ApiTestHarness.CreateClient((request, _) =>
        {
            return Task.FromResult(request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions" => ApiTestHarness.Json(ApiTestHarness.Session()),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });
        var controller = CreateController(client, CreateJar());

        var result = await controller.Start(TestContext.Current.CancellationToken);

        result.Should().BeOfType<RedirectResult>()
            .Which.Url.Should().StartWith("/?startError=");
        controller.HttpContext.Response.Headers.SetCookie.ToString().Should().BeEmpty();
    }

    private static GameApiCookieJar CreateJar()
    {
        return new GameApiCookieJar(
            Options.Create(new GameApiOptions { BaseUrl = "http://localhost:5080" }));
    }

    private static SessionController CreateController(
        GameApiClient client,
        GameApiCookieJar jar,
        string scheme = "http")
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        return new SessionController(
            client,
            jar,
            Options.Create(new WebAppSessionOptions { LifetimeDays = 7 }))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
