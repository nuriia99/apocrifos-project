using Apocrifo.Infrastructure.Impl;
using Apocrifo.Presentation.WebApi.Extensions;

using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Apocrifo.Presentation.WebApi;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddInfrastructure(configuration);
        services.AddPresentationMvc();
        services.AddApocrifoOpenTelemetry(environment);

        return services;
    }

    public static IEndpointRouteBuilder MapPresentation(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPresentationControllers();
        endpoints.MapApocrifoHealthChecks();

        return endpoints;
    }
}
