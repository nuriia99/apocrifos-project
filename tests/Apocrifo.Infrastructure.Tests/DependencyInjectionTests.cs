using Apocrifo.Infrastructure.Impl;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class DependencyInjectionTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("0", 0)]
    [InlineData("1.25", 1.25)]
    public void ParseCost_accepts_missing_and_non_negative_values(string? value, decimal expected)
    {
        var cost = DependencyInjection.ParseCost(value, "Ai:Test");

        cost.Should().Be(expected);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-0.01")]
    public void ParseCost_rejects_invalid_values(string value)
    {
        var action = () => DependencyInjection.ParseCost(value, "Ai:Test");

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*Ai:Test*");
    }
}
