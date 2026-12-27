using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Domain.Tests;

public sealed class CardValidatorTests
{
    [Fact]
    public void Valid_card_passes()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a"),
            DomainTestData.Choice("b"));

        var result = CardValidator.Validate(card);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Body_up_to_900_characters_passes()
    {
        var card = new Card(
            "acto1-01",
            1,
            CardType.Scene,
            "Title",
            new string('a', 900),
            [DomainTestData.Choice("a"), DomainTestData.Choice("b")]);

        var result = CardValidator.Validate(card);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Body_over_900_characters_fails()
    {
        var card = new Card(
            "acto1-01",
            1,
            CardType.Scene,
            "Title",
            new string('a', 901),
            [DomainTestData.Choice("a"), DomainTestData.Choice("b")]);

        var result = CardValidator.Validate(card);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
    }

    [Fact]
    public void Fewer_than_two_choices_fails()
    {
        var card = DomainTestData.Card(DomainTestData.Choice("a"));

        var result = CardValidator.Validate(card);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
    }

    [Fact]
    public void Card_without_unrestricted_choice_fails()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a", "flag:uno"),
            DomainTestData.Choice("b", "flag:dos"));

        var result = CardValidator.Validate(card);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
    }

    [Fact]
    public void Duplicate_choice_ids_fail()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a"),
            DomainTestData.Choice("a"));

        var result = CardValidator.Validate(card);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
    }

    [Fact]
    public void Invalid_card_id_fails()
    {
        var card = new Card(
            "Acto1",
            1,
            CardType.Scene,
            "Title",
            "Body",
            [DomainTestData.Choice("a"), DomainTestData.Choice("b")]);

        var result = CardValidator.Validate(card);

        result.Error!.Code.Should().Be(ErrorCodes.CardInvalid);
    }

    [Fact]
    public void Choice_effects_are_optional()
    {
        var card = DomainTestData.Card(
            DomainTestData.Choice("a", effects: [DomainTestData.Change(StateChange.Set, "scene", "acto1-02")]),
            DomainTestData.Choice("b"));

        var result = CardValidator.Validate(card);

        result.IsSuccess.Should().BeTrue();
    }
}
