using System.ClientModel;
using System.Diagnostics;
using System.Text.Json;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed class ChatClientGameMaster(
    IChatClient chatClient,
    IOptions<AiOptions> options) : IGameMaster
{
    private const float Temperature = 0.3f;
    private const int MaxOutputTokens = 1500;
    private const decimal TokensPerMillion = 1_000_000m;

    private const string SystemPrompt = """
        Eres el Máster de Apócrifo, una aventura narrativa por cartas en español.
        Recibes el estado de la partida, la carta actual y una acción libre del jugador.
        Responde SIEMPRE con un objeto JSON con esta forma:
        {"narration":"...","accepted":true,"rejectionReason":null,"stateChanges":[{"op":"inc","path":"stats.fatiga","value":1}],"citations":["canon:el-canon#tachones"]}
        Reglas:
        - narration en español, máximo 600 caracteres.
        - accepted=true si la acción es posible; false si no, con rejectionReason.
        - stateChanges solo con op set/inc/add/remove y paths válidos; máximo 5.
        - No uses la escena en stateChanges; el motor aplica la elección.
        - No inventes personajes, lugares ni objetos fuera del canon.
        - citations con referencias canon:... si usas el canon.
        """;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly AiOptions _options = options.Value;

    public async Task<MasterCall> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var stopwatch = Stopwatch.StartNew();
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, SystemPrompt),
            new(ChatRole.User, BuildUserPrompt(request))
        };

        var options = new ChatOptions
        {
            ResponseFormat = ChatResponseFormat.ForJsonSchema<MasterResponse>(),
            Temperature = Temperature,
            MaxOutputTokens = MaxOutputTokens
        };

        ChatResponse response;
        try
        {
            response = await chatClient.GetResponseAsync(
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
                ErrorCodes.MasterUnavailable,
                "El Máster no está disponible.",
                string.Empty,
                stopwatch.Elapsed);
        }
        catch (JsonException)
        {
            return Failure(
                ErrorCodes.MasterInvalidJson,
                "El Máster devolvió una respuesta inválida.",
                string.Empty,
                stopwatch.Elapsed);
        }
        catch (ClientResultException exception)
            when (exception.Status is 429 or >= 500)
        {
            return Failure(
                ErrorCodes.MasterUnavailable,
                "El Máster no está disponible.",
                string.Empty,
                stopwatch.Elapsed);
        }

        var text = response.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return Failure(
                ErrorCodes.MasterEmptyResponse,
                "El Máster devolvió una respuesta vacía.",
                text,
                stopwatch.Elapsed,
                response);
        }

        try
        {
            var master = JsonSerializer.Deserialize<MasterResponse>(text, JsonOptions);
            return master is null
                ? Failure(
                    ErrorCodes.MasterInvalidJson,
                    "El Máster devolvió una respuesta inválida.",
                    text,
                    stopwatch.Elapsed,
                    response)
                : Success(master, text, stopwatch.Elapsed, response);
        }
        catch (JsonException)
        {
            return Failure(
                ErrorCodes.MasterInvalidJson,
                "El Máster devolvió una respuesta inválida.",
                text,
                stopwatch.Elapsed,
                response);
        }
    }

    private MasterCall Success(
        MasterResponse master,
        string rawResponse,
        TimeSpan latency,
        ChatResponse response)
    {
        var inputTokens = InputTokens(response);
        var outputTokens = OutputTokens(response);

        return new MasterCall(
            OperationResult<MasterResponse>.Success(master),
            _options.Model ?? string.Empty,
            rawResponse,
            inputTokens,
            outputTokens,
            latency,
            CalculateCost(inputTokens, outputTokens));
    }

    private MasterCall Failure(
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
            _options.Model ?? string.Empty,
            rawResponse,
            inputTokens,
            outputTokens,
            latency,
            CalculateCost(inputTokens, outputTokens));
    }

    private static long InputTokens(ChatResponse? response)
    {
        return response?.Usage?.InputTokenCount ?? 0;
    }

    private static long OutputTokens(ChatResponse? response)
    {
        return response?.Usage?.OutputTokenCount ?? 0;
    }

    private decimal CalculateCost(long inputTokens, long outputTokens)
    {
        return inputTokens / TokensPerMillion * _options.InputCostPerMillionTokens
            + outputTokens / TokensPerMillion * _options.OutputCostPerMillionTokens;
    }

    private static string BuildUserPrompt(MasterRequest request)
    {
        return JsonSerializer.Serialize(
            new
            {
                state = request.State,
                card = request.Card,
                action = request.PlayerAction,
                feedback = request.Feedback
            },
            JsonOptions);
    }
}
