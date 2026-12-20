using Apocrifo.Infrastructure.Impl.Canon;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class SmartComponentsCanonEmbedderTests
{
    [Fact]
    public void Embed_returns_a_deterministic_384_dimension_vector()
    {
        using var embedder = new SmartComponentsCanonEmbedder();

        var first = embedder.Embed("El Canon es un libro único.");
        var second = embedder.Embed("El Canon es un libro único.");
        var other = embedder.Embed("La tinta brilla en los márgenes.");

        embedder.Dimensions.Should().Be(384);
        first.Length.Should().Be(384);
        first.ToArray().Should().Equal(second.ToArray());
        first.ToArray().Should().NotEqual(other.ToArray());
        first.ToArray().Should().Contain(value => value != 0f);
    }

    [Fact]
    public void Embed_rejects_blank_text()
    {
        using var embedder = new SmartComponentsCanonEmbedder();

        var action = () => embedder.Embed(" ");

        action.Should().Throw<ArgumentException>();
    }
}
