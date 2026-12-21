using System.Net.Http.Json;
using System.Text.Json;

using Apocrifo.Presentation.Contracts;
using Apocrifo.XCutting;

using Microsoft.AspNetCore.Mvc;

namespace Apocrifo.Presentation.WebApp.Services;

public sealed class GameApiClient(HttpClient httpClient)
{
    private const string CsrfHeader = "X-CSRF-TOKEN";

    public async Task<OperationResult<SessionResponse>> StartAsync(
        CancellationToken cancellationToken = default)
    {
        var tokenResult = await GetCsrfTokenAsync(cancellationToken);
        if (tokenResult.IsFailure)
        {
            return tokenResult.ToFailure<SessionResponse>();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/sessions");
        request.Headers.Add(CsrfHeader, tokenResult.Value!);

        return await SendAsync<SessionResponse>(request, cancellationToken);
    }

    public async Task<OperationResult<SessionResponse>> GetCurrentAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/sessions/current");

        return await SendAsync<SessionResponse>(request, cancellationToken);
    }

    public async Task<OperationResult<SessionResponse>> PlayAsync(
        string choiceId,
        CancellationToken cancellationToken = default)
    {
        var tokenResult = await GetCsrfTokenAsync(cancellationToken);
        if (tokenResult.IsFailure)
        {
            return tokenResult.ToFailure<SessionResponse>();
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/sessions/current/actions");
        request.Headers.Add(CsrfHeader, tokenResult.Value!);
        request.Content = JsonContent.Create(new PlayChoiceRequest(choiceId));

        return await SendAsync<SessionResponse>(request, cancellationToken);
    }

    public async Task<OperationResult<FreeActionResponse>> FreeActionAsync(
        string action,
        CancellationToken cancellationToken = default)
    {
        var tokenResult = await GetCsrfTokenAsync(cancellationToken);
        if (tokenResult.IsFailure)
        {
            return tokenResult.ToFailure<FreeActionResponse>();
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/sessions/current/free-action");
        request.Headers.Add(CsrfHeader, tokenResult.Value!);
        request.Content = JsonContent.Create(new PlayFreeActionRequest(action));

        return await SendAsync<FreeActionResponse>(request, cancellationToken);
    }

    private async Task<OperationResult<string>> GetCsrfTokenAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                "/api/antiforgery/token",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return OperationResult<string>.Failure(
                    "api_unavailable",
                    "No se pudo preparar la petición.");
            }

            var token = await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>(
                cancellationToken);

            return token is null || string.IsNullOrWhiteSpace(token.Token)
                ? OperationResult<string>.Failure(
                    "api_invalid_response",
                    "La API devolvió una respuesta inválida.")
                : OperationResult<string>.Success(token.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException)
        {
            return OperationResult<string>.Failure(
                "api_timeout",
                "La API tardó demasiado en responder.");
        }
        catch (HttpRequestException)
        {
            return OperationResult<string>.Failure(
                "api_unavailable",
                "No se pudo conectar con la API.");
        }
        catch (JsonException)
        {
            return OperationResult<string>.Failure(
                "api_invalid_response",
                "La API devolvió una respuesta inválida.");
        }
    }

    private async Task<OperationResult<T>> SendAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);

                return value is null
                    ? OperationResult<T>.Failure(
                        "api_invalid_response",
                        "La API devolvió una respuesta inválida.")
                    : OperationResult<T>.Success(value);
            }

            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
                cancellationToken);
            var code = problem?.Extensions.TryGetValue("code", out var codeValue) == true
                ? codeValue?.ToString()
                : null;

            return OperationResult<T>.Failure(
                code ?? "api_error",
                problem?.Detail ?? "No se pudo completar la acción.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException)
        {
            return OperationResult<T>.Failure(
                "api_timeout",
                "La API tardó demasiado en responder.");
        }
        catch (HttpRequestException)
        {
            return OperationResult<T>.Failure(
                "api_unavailable",
                "No se pudo conectar con la API.");
        }
        catch (JsonException)
        {
            return OperationResult<T>.Failure(
                "api_invalid_response",
                "La API devolvió una respuesta inválida.");
        }
    }


}
