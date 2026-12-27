using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApi.Extensions;
using Apocrifo.Presentation.WebApi.Mappings;
using Apocrifo.Presentation.WebApi.Security;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Apocrifo.Presentation.WebApi.Controllers;

[ApiController]
[Route("api/sessions")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SessionsController(
    StartSessionHandler startSession,
    GetSessionHandler getSession,
    PlayChoiceHandler playChoice,
    PlayFreeActionHandler playFreeAction,
    IOptions<GameSessionOptions> sessionOptions) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(RateLimitingExtensions.SessionPolicy)]
    public async Task<IActionResult> Start(CancellationToken cancellationToken)
    {
        var result = await startSession.HandleAsync(
            StartSessionHandler.DefaultStartCardId,
            cancellationToken);

        if (result.IsFailure)
        {
            return new ObjectResult(result);
        }

        var started = result.Value!;
        SessionCookie.Set(Response, started.SessionToken, sessionOptions.Value.Lifetime);

        return Created(
            "/api/sessions/current",
            SessionResponseMapper.ToResponse(started.Session));
    }

    [HttpGet("current")]
    [EnableRateLimiting(RateLimitingExtensions.SessionActionPolicy)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var sessionToken = ReadSessionToken();
        if (sessionToken is null)
        {
            return SessionRequired();
        }

        var result = await getSession.HandleAsync(sessionToken, cancellationToken);
        return result.IsFailure
            ? new ObjectResult(result)
            : Ok(SessionResponseMapper.ToResponse(result.Value!));
    }

    [HttpPost("current/actions")]
    [EnableRateLimiting(RateLimitingExtensions.SessionActionPolicy)]
    public async Task<IActionResult> Play(
        [FromBody] PlayChoiceRequest request,
        CancellationToken cancellationToken)
    {
        var sessionToken = ReadSessionToken();
        if (sessionToken is null)
        {
            return SessionRequired();
        }

        var result = await playChoice.HandleAsync(
            sessionToken,
            request.ChoiceId,
            cancellationToken);

        return result.IsFailure
            ? new ObjectResult(result)
            : Ok(SessionResponseMapper.ToResponse(result.Value!));
    }

    [HttpPost("current/free-action")]
    [EnableRateLimiting(RateLimitingExtensions.SessionActionPolicy)]
    public async Task<IActionResult> PlayFreeAction(
        [FromBody] PlayFreeActionRequest request,
        CancellationToken cancellationToken)
    {
        var sessionToken = ReadSessionToken();
        if (sessionToken is null)
        {
            return SessionRequired();
        }

        var result = await playFreeAction.HandleAsync(
            sessionToken,
            request.Action,
            cancellationToken);

        return result.IsFailure
            ? new ObjectResult(result)
            : Ok(SessionResponseMapper.ToResponse(result.Value!));
    }

    private string? ReadSessionToken()
    {
        var token = SessionCookie.Read(Request);
        return string.IsNullOrWhiteSpace(token) ? null : token;
    }

    private ObjectResult SessionRequired()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Sesión requerida",
            Detail = "No hay una sesión activa. Inicia una partida."
        };
        problem.Extensions["code"] = ApiErrorCodes.SessionTokenMissing;

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status401Unauthorized,
            ContentTypes = { "application/problem+json" }
        };
    }
}
