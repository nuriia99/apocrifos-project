using System.ClientModel;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.Infrastructure.Impl.Ai;
using Apocrifo.Infrastructure.Impl.Cards;
using Apocrifo.Infrastructure.Impl.HealthChecks;
using Apocrifo.Infrastructure.Impl.Persistence;
using Apocrifo.Infrastructure.Impl.Sessions;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using OpenAI;

namespace Apocrifo.Infrastructure.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        var connectionString = configuration.GetConnectionString("Default");

        services.Configure<PostgresOptions>(options =>
            options.ConnectionString = connectionString);

        var aiSection = configuration.GetSection(AiOptions.SectionName);
        services.Configure<AiOptions>(options =>
        {
            options.Endpoint = aiSection["Endpoint"];
            options.Model = aiSection["Model"];
            options.ApiKey = aiSection["ApiKey"];
        });

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["db"]);

        services.AddSingleton<ICardCatalog>(_ => new JsonCardCatalog(
            CardCatalogPath.Resolve(configuration["Cards:Path"], contentRootPath)));

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddSingleton<ISessionRepository, InMemorySessionRepository>();
        }
        else
        {
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<ISessionRepository, EfSessionRepository>();
        }

        services.AddSingleton<IChatClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<AiOptions>>().Value;

            if (string.IsNullOrWhiteSpace(options.Endpoint))
            {
                throw new InvalidOperationException(
                    "Ai:Endpoint is required for the game master.");
            }

            if (string.IsNullOrWhiteSpace(options.Model))
            {
                throw new InvalidOperationException(
                    "Ai:Model is required for the game master.");
            }

            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                throw new InvalidOperationException(
                    "Ai:ApiKey is required for the game master.");
            }

            var client = new OpenAIClient(
                new ApiKeyCredential(options.ApiKey),
                new OpenAIClientOptions
                {
                    Endpoint = new Uri(options.Endpoint, UriKind.Absolute)
                });

            return client.GetChatClient(options.Model).AsIChatClient();
        });

        services.AddSingleton<IGameMaster, ChatClientGameMaster>();

        return services;
    }
}
