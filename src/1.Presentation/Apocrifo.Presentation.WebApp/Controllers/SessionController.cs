using Apocrifo.Presentation.WebApp.Extensions;
using Apocrifo.Presentation.WebApp.Services;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Apocrifo.Presentation.WebApp.Controllers;

[AutoValidateAntiforgeryToken]
[EnableRateLimiting(RateLimitingExtensions.SessionStartPolicy)]
public sealed class SessionController(
    GameApiClient api,
    GameApiCookieJar cookies,
    IOptions<WebAppSessionOptions> sessionOptions) : Controller
{
    [HttpPost("/session/start")]
    public async Task<IActionResult> Start(CancellationToken cancellationToken)
    {
        var result = await api.StartAsync(cancellationToken);
        if (result.IsFailure)
        {
            var message = Uri.EscapeDataString(result.Error!.Message);
            return Redirect($"/?startError={message}");
        }

        var token = cookies.ReadSessionToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            return Redirect("/?startError=No%20se%20pudo%20iniciar%20la%20partida.");
        }

        WebAppSessionCookie.Set(
            Response,
            token,
            TimeSpan.FromDays(Math.Max(1, sessionOptions.Value.LifetimeDays)));

        return Redirect("/");
    }
}
