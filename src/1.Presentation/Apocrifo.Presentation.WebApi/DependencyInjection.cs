using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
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
        services.AddApplication();
        services.Configure<GameSessionOptions>(configuration.GetSection(GameSessionOptions.SectionName));
        services.AddInfrastructure(configuration, environment.ContentRootPath);
        if (!string.IsNullOrWhiteSpace(configuration.GetConnectionString("Default")))
        {
            services.AddScoped<SearchCanonHandler>();
            services.AddScoped<ICanonSearcher>(serviceProvider =>
                serviceProvider.GetRequiredService<SearchCanonHandler>());
        }

        services.AddPresentationMvc();
        services.AddApocrifoForwardedHeaders();
        services.AddApocrifoRateLimiting();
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
