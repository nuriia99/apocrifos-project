using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class ChoiceDeckStateTests
{
    [Fact]
    public void Cards_start_face_down_and_toggle_independently()
    {
        var deck = new ChoiceDeckState();

        deck.IsFlipped("a").Should().BeFalse();

        deck.Toggle("a");

        deck.IsFlipped("a").Should().BeTrue();
        deck.IsFlipped("b").Should().BeFalse();

        deck.Toggle("a");

        deck.IsFlipped("a").Should().BeFalse();
    }

    [Fact]
    public void Reset_turns_all_cards_face_down_again()
    {
        var deck = new ChoiceDeckState();
        deck.Toggle("a");
        deck.Toggle("b");

        deck.Reset();

        deck.IsFlipped("a").Should().BeFalse();
        deck.IsFlipped("b").Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_choice_id_is_rejected(string choiceId)
    {
        var deck = new ChoiceDeckState();

        var act = () => deck.Toggle(choiceId);

        act.Should().Throw<ArgumentException>();
    }
}
