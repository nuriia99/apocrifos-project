using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Persistence;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class GameStateSerializerTests
{
    [Fact]
    public void Round_trip_preserves_state()
    {
        var state = new GameState(
            "acto1-02",
            new Dictionary<string, int> { ["fatiga"] = 2 },
            new HashSet<string> { "margen_leido" },
            new HashSet<string> { "llave_prefecto" },
            3);

        var json = GameStateSerializer.Serialize(state);
        var result = GameStateSerializer.Deserialize(json);

        result.IsSuccess.Should().BeTrue();
        var restored = result.Value!;
        restored.SceneId.Should().Be("acto1-02");
        restored.Stats["fatiga"].Should().Be(2);
        restored.Flags.Should().Contain("margen_leido");
        restored.Inventory.Should().Contain("llave_prefecto");
        restored.Turn.Should().Be(3);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    public void Invalid_json_returns_invalid_state(string json)
    {
        var result = GameStateSerializer.Deserialize(json);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.InvalidState);
    }
}
