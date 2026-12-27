using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Presentation.WebApi.Mappings;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class SessionResponseMapperTests
{
    [Fact]
    public void ToResponse_maps_the_choice_context()
    {
        var card = new Card(
            "acto1-01",
            1,
            CardType.Scene,
            "Title",
            "Body",
            [
                new Choice("a", "Abrir", Context: "Explica por qué elegir esta opción."),
                new Choice("b", "Esperar")
            ]);
        var view = new SessionView(GameState.NewGame("acto1-01"), card);

        var response = SessionResponseMapper.ToResponse(view);

        response.Card.Choices[0].Context.Should().Be("Explica por qué elegir esta opción.");
        response.Card.Choices[1].Context.Should().BeNull();
    }
}
