using Apocrifo.XCutting;

using FluentAssertions;

using Xunit;

namespace Apocrifo.XCutting.Tests;

public sealed class OperationResultTests
{
    [Fact]
    public void Success_has_no_error()
    {
        var result = OperationResult.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Failure_carries_the_error()
    {
        var result = OperationResult.Failure("code", "message");

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(new OperationError("code", "message"));
    }

    [Fact]
    public void Generic_success_holds_the_value()
    {
        var result = OperationResult<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Generic_failure_has_no_value()
    {
        var result = OperationResult<int>.Failure("code", "message");

        result.IsFailure.Should().BeTrue();
        result.Value.Should().Be(0);
        result.Error.Should().Be(new OperationError("code", "message"));
    }

    [Fact]
    public void Failure_rejects_a_null_error()
    {
        var action = () => OperationResult.Failure(null!);

        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToFailure_preserves_the_error()
    {
        var source = OperationResult.Failure("code", "message");

        var target = source.ToFailure<int>();

        target.IsFailure.Should().BeTrue();
        target.Value.Should().Be(0);
        target.Error.Should().Be(new OperationError("code", "message"));
    }

    [Fact]
    public void ToFailure_throws_on_success()
    {
        var action = () => OperationResult.Success().ToFailure<int>();

        action.Should().Throw<InvalidOperationException>();
    }
}
