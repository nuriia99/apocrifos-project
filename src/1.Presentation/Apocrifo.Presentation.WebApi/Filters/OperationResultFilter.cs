using Apocrifo.XCutting;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Apocrifo.Presentation.WebApi.Filters;

public sealed class OperationResultFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Result is not ObjectResult { Value: OperationResult failure } || failure.IsSuccess)
        {
            return;
        }

        var problem = OperationResultProblemDetails.Create(failure, context.HttpContext);
        context.Result = new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" }
        };
    }
}
