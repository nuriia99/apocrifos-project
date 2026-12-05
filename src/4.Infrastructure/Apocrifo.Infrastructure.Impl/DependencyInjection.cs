using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.Infrastructure.Impl.HealthChecks;
using Apocrifo.Infrastructure.Impl.Persistence;
using Apocrifo.Infrastructure.Impl.Sessions;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Infrastructure.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");

        services.Configure<PostgresOptions>(options =>
            options.ConnectionString = connectionString);

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["db"]);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddSingleton<ISessionRepository, InMemorySessionRepository>();
        }
        else
        {
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<ISessionRepository, EfSessionRepository>();
        }

        return services;
    }
}
