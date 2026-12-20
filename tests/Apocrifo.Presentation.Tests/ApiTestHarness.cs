using System.Net;
using System.Net.Http.Json;

using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApp.Services;

namespace Apocrifo.Presentation.Tests;

internal static class ApiTestHarness
{
    public static GameApiClient CreateClient(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(handler))
        {
            BaseAddress = new Uri("http://localhost")
        };

        return new GameApiClient(httpClient);
    }

    public static HttpResponseMessage Json<T>(
        T value,
        HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(value)
        };
    }

    public static SessionResponse Session(
        string scene = "acto1-01",
        int turn = 1,
        string? cardId = null,
        string[]? choices = null)
    {
        var id = cardId ?? scene;
        var title = id == "acto1-02" ? "Next" : "Title";
        var choiceIds = choices ?? ["a", "b"];

        return new SessionResponse(
            new GameStateResponse(
                scene,
                new Dictionary<string, int>(),
                [],
                [],
                turn),
            new CardResponse(
                id,
                1,
                "scene",
                title,
                "Body",
                choiceIds
                    .Select(choice => new ChoiceResponse(choice, $"Choice {choice}", null))
                    .ToArray()));
    }

    public static FreeActionResponse FreeAction(
        string narration,
        bool accepted,
        string? rejectionReason,
        SessionResponse session,
        IReadOnlyList<string>? citations = null)
    {
        return new FreeActionResponse(
            narration,
            accepted,
            rejectionReason,
            session,
            citations ?? []);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return handler(request, cancellationToken);
        }
    }
}
