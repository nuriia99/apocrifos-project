using System.ClientModel;
using System.Globalization;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain.RepositoryContracts;
using Apocrifo.Infrastructure.Impl.ActionLogs;
using Apocrifo.Infrastructure.Impl.Ai;
using Apocrifo.Infrastructure.Impl.Canon;
using Apocrifo.Infrastructure.Impl.Cards;
using Apocrifo.Infrastructure.Impl.HealthChecks;
using Apocrifo.Infrastructure.Impl.Persistence;
using Apocrifo.Infrastructure.Impl.Sessions;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Npgsql;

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
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = NeonConnectionString.Normalize(connectionString);
        }

        services.Configure<PostgresOptions>(options =>
            options.ConnectionString = connectionString);

        var aiSection = configuration.GetSection(AiOptions.SectionName);
        var inputCost = ParseCost(
            aiSection["InputCostPerMillionTokens"],
            "Ai:InputCostPerMillionTokens");
        var outputCost = ParseCost(
            aiSection["OutputCostPerMillionTokens"],
            "Ai:OutputCostPerMillionTokens");
        services.Configure<AiOptions>(options =>
        {
            options.Endpoint = aiSection["Endpoint"];
            options.Model = aiSection["Model"];
            options.ApiKey = aiSection["ApiKey"];
            options.InputCostPerMillionTokens = inputCost;
            options.OutputCostPerMillionTokens = outputCost;
        });

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["db"]);

        services.AddSingleton<ICardCatalog>(_ => new JsonCardCatalog(
            CardCatalogPath.Resolve(configuration["Cards:Path"], contentRootPath)));

        var embeddingOptions = new EmbeddingModelOptions
        {
            ModelPath = configuration["Embeddings:ModelPath"],
            CacheDirectory = configuration["Embeddings:CacheDirectory"]
        };

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddSingleton<ISessionRepository, InMemorySessionRepository>();
            services.AddSingleton<IActionLogRepository, InMemoryActionLogRepository>();
            services.AddScoped<ICanonSearcher, EmptyCanonSearcher>();
        }
        else
        {
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<ISessionRepository, EfSessionRepository>();
            services.AddScoped<IActionLogRepository, EfActionLogRepository>();
            services.AddCanonSearch(connectionString, embeddingOptions);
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

            return client.GetChatClient(options.Model)
                .AsIChatClient()
                .AsBuilder()
                .UseOpenTelemetry(sourceName: ChatClientGameMaster.ActivitySourceName)
                .Build();
        });

        services.AddSingleton<IGameMaster, ChatClientGameMaster>();

        return services;
    }

    public static IServiceCollection AddCanonIngestion(
        this IServiceCollection services,
        string connectionString,
        string canonDirectory,
        EmbeddingModelOptions? embeddingOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonDirectory);
        connectionString = NeonConnectionString.Normalize(connectionString);

        services.AddPostgresVectorStore(connectionString);
        services.AddSingleton(_ => CreateCanonDataSource(connectionString));
        services.AddSingleton<ICanonSource>(_ => new FileCanonSource(canonDirectory));
        services.AddSingleton<ICanonEmbedder>(
            _ => new EmbeddingGemmaCanonEmbedder(embeddingOptions));
        services.AddScoped<ICanonChunkStore, PgVectorCanonChunkStore>();

        return services;
    }

    public static IServiceCollection AddCanonSearch(
        this IServiceCollection services,
        string connectionString,
        EmbeddingModelOptions? embeddingOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        connectionString = NeonConnectionString.Normalize(connectionString);

        services.AddSingleton(_ => CreateCanonDataSource(connectionString));
        services.AddSingleton<ICanonEmbedder>(
            _ => new EmbeddingGemmaCanonEmbedder(embeddingOptions));
        services.AddScoped<ICanonChunkSearchStore, PgVectorCanonChunkSearchStore>();

        return services;
    }

    private static NpgsqlDataSource CreateCanonDataSource(string connectionString)
    {
        return new NpgsqlDataSourceBuilder(connectionString).Build();
    }

    internal static decimal ParseCost(string? value, string key)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0m;
        }

        if (!decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var cost) || cost < 0m)
        {
            throw new InvalidOperationException(
                $"{key} must be a non-negative decimal.");
        }

        return cost;
    }
}
