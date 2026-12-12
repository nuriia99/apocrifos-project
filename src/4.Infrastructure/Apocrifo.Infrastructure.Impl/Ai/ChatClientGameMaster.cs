using System.ClientModel;
using System.Text.Json;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using Microsoft.Extensions.AI;

namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed class ChatClientGameMaster(IChatClient chatClient) : IGameMaster
{
    private const float Temperature = 0.3f;
    private const int MaxOutputTokens = 1500;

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

    public async Task<OperationResult<MasterResponse>> RespondAsync(
        MasterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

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
            return OperationResult<MasterResponse>.Failure(
                ErrorCodes.MasterUnavailable,
                "El Máster no está disponible.");
        }
        catch (JsonException)
        {
            return OperationResult<MasterResponse>.Failure(
                ErrorCodes.MasterInvalidJson,
                "El Máster devolvió una respuesta inválida.");
        }
        catch (ClientResultException exception)
            when (exception.Status is 429 or >= 500)
        {
            return OperationResult<MasterResponse>.Failure(
                ErrorCodes.MasterUnavailable,
                "El Máster no está disponible.");
        }

        var text = response.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            return OperationResult<MasterResponse>.Failure(
                ErrorCodes.MasterEmptyResponse,
                "El Máster devolvió una respuesta vacía.");
        }

        try
        {
            var master = JsonSerializer.Deserialize<MasterResponse>(text, JsonOptions);
            return master is null
                ? OperationResult<MasterResponse>.Failure(
                    ErrorCodes.MasterInvalidJson,
                    "El Máster devolvió una respuesta inválida.")
                : OperationResult<MasterResponse>.Success(master);
        }
        catch (JsonException)
        {
            return OperationResult<MasterResponse>.Failure(
                ErrorCodes.MasterInvalidJson,
                "El Máster devolvió una respuesta inválida.");
        }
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
