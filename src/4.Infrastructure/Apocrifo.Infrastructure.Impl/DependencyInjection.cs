using Apocrifo.Infrastructure.Impl.HealthChecks;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Infrastructure.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<PostgresOptions>(options =>
            options.ConnectionString = configuration.GetConnectionString("Default"));

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["db"]);

        return services;
    }
}
