using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Domain.Tests;

public sealed class GameEngineTests
{
    [Fact]
    public void ApplyChoice_applies_card_and_choice_effects()
    {
        var state = DomainTestData.State();
        var card = DomainTestData.CardWithEffects(
            [
                DomainTestData.Change(StateChange.Set, "scene", "acto1-02"),
                DomainTestData.Change(StateChange.Add, "flags.sello_roto", true)
            ],
            DomainTestData.Choice(
                "a",
                effects:
                [
                    DomainTestData.Change(StateChange.Inc, "stats.fatiga", 1),
                    DomainTestData.Change(StateChange.Add, "inventory.llave", true)
                ]),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(state, card, "a");

        result.IsSuccess.Should().BeTrue();
        var next = result.Value!;
        next.SceneId.Should().Be("acto1-02");
        next.Flags.Should().Contain("sello_roto");
        next.Inventory.Should().Contain("llave");
        next.Stats["fatiga"].Should().Be(1);
        next.Turn.Should().Be(2);
        state.Flags.Should().BeEmpty();
        state.Turn.Should().Be(1);
    }

    [Fact]
    public void Choice_effects_are_applied_after_card_effects()
    {
        var card = DomainTestData.CardWithEffects(
            [DomainTestData.Change(StateChange.Set, "scene", "acto1-02")],
            DomainTestData.Choice(
                "a",
                effects: [DomainTestData.Change(StateChange.Set, "scene", "acto1-03")]),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Value!.SceneId.Should().Be("acto1-03");
    }

    [Fact]
    public void ApplyChoice_returns_choice_not_found()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "z");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.ChoiceNotFound);
    }

    [Fact]
    public void ApplyChoice_returns_choice_locked_when_flag_is_missing()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a", "flag:llave_prefecto"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.ChoiceLocked);
    }

    [Fact]
    public void ApplyChoice_supports_item_requirement()
    {
        var state = DomainTestData.State(inventory: ["llave"]);
        var card = DomainTestData.Card(
            DomainTestData.Choice("a", "item:llave"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(state, card, "a");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Turn.Should().Be(2);
    }

    [Fact]
    public void ApplyChoice_returns_invalid_requirement_for_unknown_kind()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a", "stat:fatiga"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.InvalidRequirement);
    }

    [Fact]
    public void ApplyChoice_returns_invalid_path()
    {
        var card = DomainTestData.CardWithEffects(
            [DomainTestData.Change(StateChange.Set, "unknown.foo", "x")],
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.InvalidPath);
    }

    [Fact]
    public void ApplyChoice_returns_invalid_operation_for_scene_inc()
    {
        var card = DomainTestData.CardWithEffects(
            [DomainTestData.Change(StateChange.Inc, "scene", "x")],
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.InvalidOperation);
    }

    [Fact]
    public void ApplyChoice_returns_invalid_value_for_non_integer_stat()
    {
        var card = DomainTestData.CardWithEffects(
            [DomainTestData.Change(StateChange.Set, "stats.fatiga", "mucho")],
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.InvalidValue);
    }

    [Fact]
    public void ApplyChoice_returns_invariant_violated_for_negative_stat()
    {
        var card = DomainTestData.CardWithEffects(
            [DomainTestData.Change(StateChange.Inc, "stats.fatiga", -1)],
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.InvariantViolated);
    }

    [Fact]
    public void ApplyChoice_returns_unsupported_operation_for_move()
    {
        var card = DomainTestData.CardWithEffects(
            [DomainTestData.Change(StateChange.Move, "inventory.llave", "inventory.llave_rota")],
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.UnsupportedOperation);
    }

    [Fact]
    public void ApplyChoice_returns_too_many_changes()
    {
        var effects = Enumerable.Range(1, 6)
            .Select(index => DomainTestData.Change(StateChange.Set, "scene", $"acto1-0{index}"))
            .ToArray();

        var card = DomainTestData.CardWithEffects(
            effects,
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.Error!.Code.Should().Be(ErrorCodes.TooManyChanges);
    }

    [Fact]
    public void ApplyMasterChanges_applies_valid_changes()
    {
        var state = DomainTestData.State();

        var result = GameEngine.ApplyMasterChanges(
            state,
            [
                DomainTestData.Change(StateChange.Set, "scene", "acto1-02"),
                DomainTestData.Change(StateChange.Inc, "stats.fatiga", 1)
            ]);

        result.IsSuccess.Should().BeTrue();
        result.Value!.SceneId.Should().Be("acto1-02");
        result.Value.Stats["fatiga"].Should().Be(1);
        result.Value.Turn.Should().Be(2);
        state.Turn.Should().Be(1);
    }

    [Fact]
    public void ApplyMasterChanges_returns_too_many_changes()
    {
        var changes = Enumerable.Range(1, 6)
            .Select(index => DomainTestData.Change(StateChange.Set, "scene", $"acto1-0{index}"))
            .ToArray();

        var result = GameEngine.ApplyMasterChanges(DomainTestData.State(), changes);

        result.Error!.Code.Should().Be(ErrorCodes.TooManyChanges);
    }

    [Fact]
    public void ApplyMasterChanges_returns_invariant_for_negative_stat()
    {
        var result = GameEngine.ApplyMasterChanges(
            DomainTestData.State(),
            [DomainTestData.Change(StateChange.Inc, "stats.fatiga", -1)]);

        result.Error!.Code.Should().Be(ErrorCodes.InvariantViolated);
    }

    [Fact]
    public void ApplyMasterChanges_accepts_five_changes()
    {
        var changes = Enumerable.Range(1, 5)
            .Select(index => DomainTestData.Change(StateChange.Set, "scene", $"acto1-0{index}"))
            .ToArray();

        var result = GameEngine.ApplyMasterChanges(DomainTestData.State(), changes);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Turn.Should().Be(2);
    }

    [Fact]
    public void ApplyChoice_supports_flag_set_and_remove()
    {
        var card = DomainTestData.CardWithEffects(
            [
                DomainTestData.Change(StateChange.Set, "flags.visible", true),
                DomainTestData.Change(StateChange.Remove, "flags.visible", null)
            ],
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = GameEngine.ApplyChoice(DomainTestData.State(), card, "a");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Flags.Should().NotContain("visible");
    }
}
