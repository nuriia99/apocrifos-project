using System.Text.Json;

using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Infrastructure.Impl.Persistence;

internal static class GameStateSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    public static string Serialize(GameState state)
    {
        return JsonSerializer.Serialize(GameStateSnapshot.From(state), SerializerOptions);
    }

    public static OperationResult<GameState> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Failure("Stored game state is empty.");
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<GameStateSnapshot>(json, SerializerOptions);
            return snapshot is null
                ? Failure("Stored game state is empty.")
                : OperationResult<GameState>.Success(snapshot.ToState());
        }
        catch (JsonException)
        {
            return Failure("Stored game state is not valid JSON.");
        }
    }

    private static OperationResult<GameState> Failure(string message)
    {
        return OperationResult<GameState>.Failure(ErrorCodes.InvalidState, message);
    }
}
