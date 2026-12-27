using System.ClientModel;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed class ChatClientGameMaster(
    GameMasterClients clients,
    IOptions<AiOptions> options,
    TimeProvider timeProvider) : IGameMaster
{
    public const string ActivitySourceName = "Apocrifo.Ai";

    internal const string QuotaExhaustedMessage =
        "Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.";

    internal static readonly TimeSpan QuotaCooldown = TimeSpan.FromSeconds(60);

    private const float Temperature = 0.3f;
    private const int MaxOutputTokens = 1500;
    private const decimal TokensPerMillion = 1_000_000m;

    private const string SystemPrompt = """
        Eres el Máster de Apócrifo, una aventura narrativa por cartas en español.
        Recibes el estado de la partida, la carta actual y una acción libre del jugador.
        Responde SIEMPRE con un objeto JSON con esta forma:
        {"narration":"...","accepted":true,"rejectionReason":null,"stateChanges":[{"op":"inc","path":"stats.fatiga","value":1}],"citations":["canon:el-canon#tachones"]}
        Reglas:
        - narration en español, máximo 600 caracteres, en segunda persona.
        - accepted=true si la acción es posible; false si no, con rejectionReason.
        - Si la acción es imposible, absurda o rompe el canon, accepted=false y rejectionReason breve; no inventes stateChanges para justificarla.
        - No narres como ocurrido nada que no hayas aceptado.
        - stateChanges solo con op set/inc/add/remove y paths válidos; máximo 5.
        - No propongas cambios sobre la escena (ni `scene` ni `sceneId`); la carta actual manda.
        - Recibirás `canon` con fragmentos de la lore. Úsalos como única fuente para hechos del mundo.
        - citations solo con los citation exactos de los fragmentos de `canon` que uses; si no usas ninguno, deja citations vacío.
        - No inventes personajes, lugares ni objetos que no aparezcan en el estado, la carta o `canon`.
        - Si `canon` está vacío o no cubre un dato, no lo afirmes ni lo inventes.
        """;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions PromptJsonOptions = CreatePromptJsonOptions();

    private readonly AiOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;
    private long _primaryQuotaExhaustedUntilUtcTicks;
    private long _fallbackQuotaExhaustedUntilUtcTicks;

    public async Task<MasterCall> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var primary = PrimaryRoute();
        var fallback = FallbackRoute();

        if (IsQuotaExhausted(isFallback: false))
        {
            if (fallback is not null && !IsQuotaExhausted(isFallback: true))
            {
                return await CallRouteAsync(
                    fallback,
                    request,
                    Stopwatch.StartNew(),
                    cancellationToken);
            }

            return QuotaFailure(fallback ?? primary, TimeSpan.Zero);
        }

        var stopwatch = Stopwatch.StartNew();
        var primaryCall = await CallRouteAsync(primary, request, stopwatch, cancellationToken);
        if (primaryCall.Response.IsSuccess
            || fallback is null
            || primaryCall.Response.Error?.Code != ErrorCodes.MasterQuotaExhausted)
        {
            return primaryCall;
        }

        if (IsQuotaExhausted(isFallback: true))
        {
            return QuotaFailure(fallback, stopwatch.Elapsed);
        }

        return await CallRouteAsync(fallback, request, stopwatch, cancellationToken);
    }

    private async Task<MasterCall> CallRouteAsync(
        ModelRoute route,
        MasterRequest request,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, SystemPrompt),
            new(ChatRole.User, BuildUserPrompt(request))
        };

        var options = new ChatOptions
        {
            ModelId = route.Model,
            ResponseFormat = ChatResponseFormat.ForJsonSchema<MasterResponse>(),
            Temperature = Temperature,
            MaxOutputTokens = MaxOutputTokens
        };

        ChatResponse response;
        try
        {
            response = await route.Client.GetResponseAsync(
                messages,
                options,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
            when (exception is HttpRequestException or TaskCanceledException or IOException)
        {
            return Failure(
                route,
                ErrorCodes.MasterUnavailable,
                "El Máster no está disponible.",
                string.Empty,
                stopwatch.Elapsed);
        }
        catch (JsonException)
        {
            return Failure(
                route,
                ErrorCodes.MasterInvalidJson,
                "El Máster devolvió una respuesta inválida.",
                string.Empty,
                stopwatch.Elapsed);
        }
        catch (ClientResultException exception) when (exception.Status == 429)
        {
            MarkQuotaExhausted(route.IsFallback);
            return QuotaFailure(route, stopwatch.Elapsed);
        }
        catch (ClientResultException exception) when (exception.Status >= 500)
        {
            return Failure(
                route,
                ErrorCodes.MasterUnavailable,
                "El Máster no está disponible.",
                string.Empty,
                stopwatch.Elapsed);
        }

        var text = response.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return Failure(
                route,
                ErrorCodes.MasterEmptyResponse,
                "El Máster devolvió una respuesta vacía.",
                text,
                stopwatch.Elapsed);
        }

        try
        {
            var master = JsonSerializer.Deserialize<MasterResponse>(text, JsonOptions);
            return master is null
                ? Failure(
                    route,
                    ErrorCodes.MasterInvalidJson,
                    "El Máster devolvió una respuesta inválida.",
                    text,
                    stopwatch.Elapsed,
                    response)
                : Success(route, master, text, stopwatch.Elapsed, response);
        }
        catch (JsonException)
        {
            return Failure(
                route,
                ErrorCodes.MasterInvalidJson,
                "El Máster devolvió una respuesta inválida.",
                text,
                stopwatch.Elapsed,
                response);
        }
    }

    private MasterCall QuotaFailure(ModelRoute route, TimeSpan latency)
    {
        return Failure(
            route,
            ErrorCodes.MasterQuotaExhausted,
            QuotaExhaustedMessage,
            string.Empty,
            latency);
    }

    private MasterCall Success(
        ModelRoute route,
        MasterResponse master,
        string rawResponse,
        TimeSpan latency,
        ChatResponse response)
    {
        var inputTokens = InputTokens(response);
        var outputTokens = OutputTokens(response);

        return new MasterCall(
            OperationResult<MasterResponse>.Success(master),
            route.Model,
            rawResponse,
            inputTokens,
            outputTokens,
            latency,
            CalculateCost(route, inputTokens, outputTokens));
    }

    private MasterCall Failure(
        ModelRoute route,
        string code,
        string message,
        string rawResponse,
        TimeSpan latency,
        ChatResponse? response = null)
    {
        var inputTokens = InputTokens(response);
        var outputTokens = OutputTokens(response);

        return new MasterCall(
            OperationResult<MasterResponse>.Failure(code, message),
            route.Model,
            rawResponse,
            inputTokens,
            outputTokens,
            latency,
            CalculateCost(route, inputTokens, outputTokens));
    }

    private static long InputTokens(ChatResponse? response)
    {
        return response?.Usage?.InputTokenCount ?? 0;
    }

    private static long OutputTokens(ChatResponse? response)
    {
        return response?.Usage?.OutputTokenCount ?? 0;
    }

    private static decimal CalculateCost(
        ModelRoute route,
        long inputTokens,
        long outputTokens)
    {
        return inputTokens / TokensPerMillion * route.InputCostPerMillionTokens
            + outputTokens / TokensPerMillion * route.OutputCostPerMillionTokens;
    }

    private ModelRoute PrimaryRoute()
    {
        return new ModelRoute(
            clients.Primary,
            _options.Model ?? string.Empty,
            _options.InputCostPerMillionTokens,
            _options.OutputCostPerMillionTokens,
            IsFallback: false);
    }

    private ModelRoute? FallbackRoute()
    {
        if (clients.Fallback is null
            || _options.Fallback is not { } fallback
            || string.IsNullOrWhiteSpace(fallback.Model))
        {
            return null;
        }

        return new ModelRoute(
            clients.Fallback,
            fallback.Model,
            fallback.InputCostPerMillionTokens,
            fallback.OutputCostPerMillionTokens,
            IsFallback: true);
    }

    private bool IsQuotaExhausted(bool isFallback)
    {
        var until = isFallback
            ? Interlocked.Read(ref _fallbackQuotaExhaustedUntilUtcTicks)
            : Interlocked.Read(ref _primaryQuotaExhaustedUntilUtcTicks);
        return until > _timeProvider.GetUtcNow().UtcTicks;
    }

    private void MarkQuotaExhausted(bool isFallback)
    {
        var until = _timeProvider.GetUtcNow().Add(QuotaCooldown).UtcTicks;
        if (isFallback)
        {
            Interlocked.Exchange(ref _fallbackQuotaExhaustedUntilUtcTicks, until);
            return;
        }

        Interlocked.Exchange(ref _primaryQuotaExhaustedUntilUtcTicks, until);
    }

    private static string BuildUserPrompt(MasterRequest request)
    {
        return JsonSerializer.Serialize(
            new
            {
                state = request.State,
                card = request.Card,
                action = request.PlayerAction,
                feedback = request.Feedback,
                canon = request.CanonExcerpts ?? []
            },
            PromptJsonOptions);
    }

    private static JsonSerializerOptions CreatePromptJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonOptions);
        options.TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                static typeInfo =>
                {
                    if (typeInfo.Type != typeof(Choice))
                    {
                        return;
                    }

                    for (var index = typeInfo.Properties.Count - 1; index >= 0; index--)
                    {
                        if (typeInfo.Properties[index].AttributeProvider
                                is PropertyInfo property
                            && property.Name == nameof(Choice.Context))
                        {
                            typeInfo.Properties.RemoveAt(index);
                        }
                    }
                }
            }
        };
        return options;
    }

    private sealed record ModelRoute(
        IChatClient Client,
        string Model,
        decimal InputCostPerMillionTokens,
        decimal OutputCostPerMillionTokens,
        bool IsFallback);
}
