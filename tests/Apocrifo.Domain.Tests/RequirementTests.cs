using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Domain.Tests;

public sealed class RequirementTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void No_requirement_is_satisfied(string? requires)
    {
        var result = Requirement.IsSatisfied(DomainTestData.State(), requires);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Flag_requirement_is_satisfied_when_flag_exists()
    {
        var state = DomainTestData.State(flags: ["llave_prefecto"]);

        var result = Requirement.IsSatisfied(state, "flag:llave_prefecto");

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Flag_requirement_is_locked_when_flag_is_missing()
    {
        var result = Requirement.IsSatisfied(DomainTestData.State(), "flag:llave_prefecto");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.ChoiceLocked);
    }

    [Fact]
    public void Item_requirement_is_satisfied_when_item_exists()
    {
        var state = DomainTestData.State(inventory: ["llave"]);

        var result = Requirement.IsSatisfied(state, "item:llave");

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Item_requirement_is_locked_when_item_is_missing()
    {
        var result = Requirement.IsSatisfied(DomainTestData.State(), "item:llave");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.ChoiceLocked);
    }

    [Theory]
    [InlineData("stat:fatiga")]
    [InlineData("unknown:value")]
    public void Unknown_requirement_kind_is_invalid(string requires)
    {
        var result = Requirement.IsSatisfied(DomainTestData.State(), requires);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.InvalidRequirement);
    }

    [Theory]
    [InlineData("flag")]
    [InlineData(":value")]
    [InlineData("flag:")]
    public void Malformed_requirement_is_invalid(string requires)
    {
        var result = Requirement.IsSatisfied(DomainTestData.State(), requires);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.InvalidRequirement);
    }
}
