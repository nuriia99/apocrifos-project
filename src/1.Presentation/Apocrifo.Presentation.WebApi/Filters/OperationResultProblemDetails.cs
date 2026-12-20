using System.Diagnostics;

using Apocrifo.Domain;
using Apocrifo.XCutting;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Apocrifo.Presentation.WebApi.Filters;

public static class OperationResultProblemDetails
{
    private const string SaveFailed = "save_failed";

    public static ProblemDetails Create(OperationResult result, HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(context);

        var error = result.Error ?? new OperationError("unknown", "Unknown error.");
        var status = StatusFor(error.Code);
        var problem = new ProblemDetails
        {
            Status = status,
            Title = TitleFor(status),
            Detail = error.Message,
            Instance = context.Request.Path.ToString()
        };

        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        return problem;
    }

    public static int StatusFor(string code)
    {
        return code switch
        {
            ErrorCodes.SessionNotFound => StatusCodes.Status404NotFound,
            ErrorCodes.ChoiceNotFound => StatusCodes.Status400BadRequest,
            ErrorCodes.ChoiceLocked => StatusCodes.Status409Conflict,
            ErrorCodes.TooManyChanges => StatusCodes.Status409Conflict,
            ErrorCodes.InvariantViolated => StatusCodes.Status409Conflict,
            ErrorCodes.MasterEmptyResponse => StatusCodes.Status502BadGateway,
            ErrorCodes.MasterInvalidJson => StatusCodes.Status502BadGateway,
            ErrorCodes.MasterInvalidResponse => StatusCodes.Status502BadGateway,
            ErrorCodes.MasterUnavailable => StatusCodes.Status503ServiceUnavailable,
            ErrorCodes.MasterQuotaExhausted => StatusCodes.Status429TooManyRequests,
            SaveFailed => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };
    }

    private static string TitleFor(int status)
    {
        return status switch
        {
            StatusCodes.Status400BadRequest => "Solicitud inválida",
            StatusCodes.Status404NotFound => "No encontrado",
            StatusCodes.Status409Conflict => "Conflicto de estado",
            StatusCodes.Status429TooManyRequests => "Modo gratuito agotado",
            StatusCodes.Status502BadGateway => "El Máster no está disponible",
            StatusCodes.Status503ServiceUnavailable => "Servicio no disponible",
            _ => "Error interno"
        };
    }
}
