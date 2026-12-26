using Apocrifo.Infrastructure.Impl;

using FluentAssertions;

using Microsoft.Extensions.Configuration;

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

    [Fact]
    public void ParseFallbackOptions_returns_null_without_fallback_configuration()
    {
        var configuration = new ConfigurationBuilder().Build();

        var result = DependencyInjection.ParseFallbackOptions(
            configuration.GetSection("Ai:Fallback"));

        result.Should().BeNull();
    }

    [Fact]
    public void ParseFallbackOptions_reads_route_and_costs()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Ai:Fallback:Endpoint"] = "https://fallback.example.test/v1",
            ["Ai:Fallback:Model"] = "fallback-model",
            ["Ai:Fallback:ApiKey"] = "test-key",
            ["Ai:Fallback:InputCostPerMillionTokens"] = "1.5",
            ["Ai:Fallback:OutputCostPerMillionTokens"] = "2.5"
        });

        var result = DependencyInjection.ParseFallbackOptions(
            configuration.GetSection("Ai:Fallback"));

        result.Should().NotBeNull();
        result!.Endpoint.Should().Be("https://fallback.example.test/v1");
        result.Model.Should().Be("fallback-model");
        result.ApiKey.Should().Be("test-key");
        result.InputCostPerMillionTokens.Should().Be(1.5m);
        result.OutputCostPerMillionTokens.Should().Be(2.5m);
    }

    [Theory]
    [InlineData(null, "fallback-model", "test-key")]
    [InlineData("https://fallback.example.test/v1", null, "test-key")]
    [InlineData("https://fallback.example.test/v1", "fallback-model", null)]
    public void ParseFallbackOptions_rejects_incomplete_configuration(
        string? endpoint,
        string? model,
        string? apiKey)
    {
        var values = new Dictionary<string, string?>();
        if (endpoint is not null)
        {
            values["Ai:Fallback:Endpoint"] = endpoint;
        }

        if (model is not null)
        {
            values["Ai:Fallback:Model"] = model;
        }

        if (apiKey is not null)
        {
            values["Ai:Fallback:ApiKey"] = apiKey;
        }

        var configuration = BuildConfiguration(values);
        var action = () => DependencyInjection.ParseFallbackOptions(
            configuration.GetSection("Ai:Fallback"));

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*Ai:Fallback*");
    }

    [Fact]
    public void ParseFallbackOptions_rejects_invalid_cost()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Ai:Fallback:Endpoint"] = "https://fallback.example.test/v1",
            ["Ai:Fallback:Model"] = "fallback-model",
            ["Ai:Fallback:ApiKey"] = "test-key",
            ["Ai:Fallback:InputCostPerMillionTokens"] = "-1"
        });

        var action = () => DependencyInjection.ParseFallbackOptions(
            configuration.GetSection("Ai:Fallback"));

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*Ai:Fallback:InputCostPerMillionTokens*");
    }

    private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}
