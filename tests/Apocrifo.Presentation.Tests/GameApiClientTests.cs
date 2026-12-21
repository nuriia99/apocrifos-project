using System.Net;
using System.Text.Json;

using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class GameApiClientTests
{
    [Fact]
    public async Task StartAsync_requests_a_csrf_token_then_starts_the_session()
    {
        var requests = new List<CapturedRequest>();
        var client = ApiTestHarness.CreateClient(async (request, cancellationToken) =>
        {
            requests.Add(await CaptureAsync(request, cancellationToken));

            return request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions" => ApiTestHarness.Json(ApiTestHarness.Session()),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            };
        });

        var result = await client.StartAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Card.Id.Should().Be("acto1-01");
        requests.Should().HaveCount(2);
        requests[0].Path.Should().Be("/api/antiforgery/token");
        requests[0].CsrfToken.Should().BeNull();
        requests[1].Path.Should().Be("/api/sessions");
        requests[1].Method.Should().Be(HttpMethod.Post);
        requests[1].CsrfToken.Should().Be("csrf-token");
    }

    [Fact]
    public async Task GetCurrentAsync_requests_the_current_session_without_csrf()
    {
        var requests = new List<CapturedRequest>();
        var client = ApiTestHarness.CreateClient(async (request, cancellationToken) =>
        {
            requests.Add(await CaptureAsync(request, cancellationToken));

            return request.RequestUri!.AbsolutePath switch
            {
                "/api/sessions/current" => ApiTestHarness.Json(
                    ApiTestHarness.Session("acto1-02", 2, "acto1-02")),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            };
        });

        var result = await client.GetCurrentAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Card.Id.Should().Be("acto1-02");
        requests.Should().ContainSingle();
        requests[0].Path.Should().Be("/api/sessions/current");
        requests[0].Method.Should().Be(HttpMethod.Get);
        requests[0].CsrfToken.Should().BeNull();
    }

    [Fact]
    public async Task PlayAsync_sends_the_choice_with_the_csrf_token()
    {
        var requests = new List<CapturedRequest>();
        var client = ApiTestHarness.CreateClient(async (request, cancellationToken) =>
        {
            requests.Add(await CaptureAsync(request, cancellationToken));

            return request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current/actions" => ApiTestHarness.Json(
                    ApiTestHarness.Session("acto1-02", 2, "acto1-02")),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            };
        });

        var result = await client.PlayAsync(
            "a",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Card.Id.Should().Be("acto1-02");
        requests.Should().HaveCount(2);
        requests[1].Path.Should().Be("/api/sessions/current/actions");
        requests[1].CsrfToken.Should().Be("csrf-token");

        using var body = JsonDocument.Parse(requests[1].Body!);
        body.RootElement.GetProperty("choiceId").GetString().Should().Be("a");
    }

    [Fact]
    public async Task FreeActionAsync_sends_the_text_and_returns_the_narration()
    {
        var requests = new List<CapturedRequest>();
        var client = ApiTestHarness.CreateClient(async (request, cancellationToken) =>
        {
            requests.Add(await CaptureAsync(request, cancellationToken));

            return request.RequestUri!.AbsolutePath switch
            {
                "/api/antiforgery/token" => ApiTestHarness.Json(
                    new AntiforgeryTokenResponse("csrf-token")),
                "/api/sessions/current/free-action" => ApiTestHarness.Json(
                    ApiTestHarness.FreeAction(
                        "La puerta cede.",
                        true,
                        null,
                        ApiTestHarness.Session())),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            };
        });

        var result = await client.FreeActionAsync(
            "intento abrir la puerta",
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Narration.Should().Be("La puerta cede.");
        result.Value.Session.Card.Id.Should().Be("acto1-01");
        requests.Should().HaveCount(2);
        requests[1].Path.Should().Be("/api/sessions/current/free-action");
        requests[1].CsrfToken.Should().Be("csrf-token");

        using var body = JsonDocument.Parse(requests[1].Body!);
        body.RootElement.GetProperty("action").GetString().Should().Be("intento abrir la puerta");
    }

    [Fact]
    public async Task StartAsync_maps_a_problem_details_response()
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
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Solicitud inválida",
                        Detail = "Esa opción no está disponible.",
                        Extensions = { ["code"] = "choice_locked" }
                    },
                    HttpStatusCode.BadRequest),
                _ => throw new InvalidOperationException(request.RequestUri.ToString())
            });
        });

        var result = await client.StartAsync(TestContext.Current.CancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("choice_locked");
        result.Error.Message.Should().Be("Esa opción no está disponible.");
    }

    [Fact]
    public async Task StartAsync_maps_a_network_failure()
    {
        var client = ApiTestHarness.CreateClient(
            (_, _) => throw new HttpRequestException("down"));

        var result = await client.StartAsync(TestContext.Current.CancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("api_unavailable");
    }

    [Fact]
    public async Task StartAsync_stops_when_the_csrf_endpoint_fails()
    {
        var calls = 0;
        var client = ApiTestHarness.CreateClient((_, _) =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        });

        var result = await client.StartAsync(TestContext.Current.CancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("api_unavailable");
        calls.Should().Be(1);
    }

    private static async Task<CapturedRequest> CaptureAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var csrfToken = request.Headers.TryGetValues("X-CSRF-TOKEN", out var values)
            ? values.Single()
            : null;
        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return new CapturedRequest(
            request.RequestUri!.AbsolutePath,
            request.Method,
            csrfToken,
            body);
    }

    private sealed record CapturedRequest(
        string Path,
        HttpMethod Method,
        string? CsrfToken,
        string? Body);
}
