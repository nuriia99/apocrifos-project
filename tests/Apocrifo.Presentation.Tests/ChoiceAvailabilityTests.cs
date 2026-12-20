using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class ChoiceAvailabilityTests
{
    [Fact]
    public void Choice_without_requirement_is_available()
    {
        var choice = new ChoiceResponse("a", "Abrir la puerta", null);
        var state = State();

        ChoiceAvailability.IsAvailable(choice, state).Should().BeTrue();
    }

    [Fact]
    public void Item_requirement_is_available_when_item_is_in_inventory()
    {
        var choice = new ChoiceResponse("b", "Abrir con la llave", "item:llave_prefecto");
        var state = State(inventory: ["llave_prefecto"]);

        ChoiceAvailability.IsAvailable(choice, state).Should().BeTrue();
    }

    [Fact]
    public void Item_requirement_is_locked_when_item_is_missing()
    {
        var choice = new ChoiceResponse("b", "Abrir con la llave", "item:llave_prefecto");
        var state = State();

        ChoiceAvailability.IsAvailable(choice, state).Should().BeFalse();
    }

    [Fact]
    public void Flag_requirement_is_available_when_flag_is_present()
    {
        var choice = new ChoiceResponse("c", "Seguir al testigo", "flag:testigo_visto");
        var state = State(flags: ["testigo_visto"]);

        ChoiceAvailability.IsAvailable(choice, state).Should().BeTrue();
    }

    [Fact]
    public void Malformed_requirement_is_locked()
    {
        var choice = new ChoiceResponse("d", "Opción rara", "stat:fatiga");
        var state = State();

        ChoiceAvailability.IsAvailable(choice, state).Should().BeFalse();
    }

    private static GameStateResponse State(
        IReadOnlyList<string>? flags = null,
        IReadOnlyList<string>? inventory = null)
    {
        return new GameStateResponse(
            "acto1-01",
            new Dictionary<string, int>(),
            flags ?? [],
            inventory ?? [],
            1);
    }
}
