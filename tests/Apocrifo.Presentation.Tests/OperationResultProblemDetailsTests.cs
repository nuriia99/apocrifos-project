using Apocrifo.Domain;
using Apocrifo.Presentation.WebApi.Filters;
using Apocrifo.XCutting;

using FluentAssertions;

using Microsoft.AspNetCore.Http;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class OperationResultProblemDetailsTests
{
    [Theory]
    [InlineData(ErrorCodes.SessionNotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorCodes.ChoiceNotFound, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorCodes.ChoiceLocked, StatusCodes.Status409Conflict)]
    [InlineData(ErrorCodes.TooManyChanges, StatusCodes.Status409Conflict)]
    [InlineData(ErrorCodes.InvariantViolated, StatusCodes.Status409Conflict)]
    [InlineData(ErrorCodes.CardNotFound, StatusCodes.Status500InternalServerError)]
    [InlineData(ErrorCodes.CardInvalid, StatusCodes.Status500InternalServerError)]
    [InlineData(ErrorCodes.InvalidState, StatusCodes.Status500InternalServerError)]
    [InlineData(ErrorCodes.MasterEmptyResponse, StatusCodes.Status502BadGateway)]
    [InlineData(ErrorCodes.MasterInvalidJson, StatusCodes.Status502BadGateway)]
    [InlineData(ErrorCodes.MasterInvalidResponse, StatusCodes.Status502BadGateway)]
    [InlineData(ErrorCodes.MasterUnavailable, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(ErrorCodes.MasterQuotaExhausted, StatusCodes.Status429TooManyRequests)]
    [InlineData("save_failed", StatusCodes.Status503ServiceUnavailable)]
    [InlineData("unknown", StatusCodes.Status500InternalServerError)]
    public void StatusFor_maps_the_error_code(string code, int expected)
    {
        OperationResultProblemDetails.StatusFor(code).Should().Be(expected);
    }

    [Fact]
    public void Create_maps_free_quota_exhaustion_to_429()
    {
        var context = new DefaultHttpContext();
        var result = OperationResult<GameState>.Failure(
            ErrorCodes.MasterQuotaExhausted,
            "Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.");

        var problem = OperationResultProblemDetails.Create(result, context);

        problem.Status.Should().Be(StatusCodes.Status429TooManyRequests);
        problem.Title.Should().Be("Modo gratuito agotado");
        problem.Detail.Should().Be("Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.");
        problem.Extensions["code"].Should().Be(ErrorCodes.MasterQuotaExhausted);
    }

    [Fact]
    public void Create_builds_a_problem_with_code_and_trace_id()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/sessions/current";
        context.TraceIdentifier = "trace-id";
        var result = OperationResult<GameState>.Failure(
            ErrorCodes.SessionNotFound,
            "Session was not found.");

        var problem = OperationResultProblemDetails.Create(result, context);

        problem.Status.Should().Be(StatusCodes.Status404NotFound);
        problem.Instance.Should().Be("/api/sessions/current");
        problem.Extensions["code"].Should().Be(ErrorCodes.SessionNotFound);
        problem.Extensions["traceId"].Should().NotBeNull();
    }
}
