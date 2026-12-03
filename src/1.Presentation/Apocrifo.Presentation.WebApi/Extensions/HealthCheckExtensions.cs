using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Apocrifo.Presentation.WebApi.Extensions;

public static class HealthCheckExtensions
{
    public static IEndpointRouteBuilder MapApocrifoHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health");
        return endpoints;
    }
}
