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
        var fallback = ParseFallbackOptions(aiSection.GetSection("Fallback"));
        services.Configure<AiOptions>(options =>
        {
            options.Endpoint = aiSection["Endpoint"];
            options.Model = aiSection["Model"];
            options.ApiKey = aiSection["ApiKey"];
            options.InputCostPerMillionTokens = inputCost;
            options.OutputCostPerMillionTokens = outputCost;
            options.Fallback = fallback;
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

        services.AddSingleton<GameMasterClients>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<AiOptions>>().Value;
            var primary = CreateChatClient(
                options.Endpoint,
                options.Model,
                options.ApiKey,
                "Ai");
            var fallback = options.Fallback is { } fallbackOptions
                ? CreateChatClient(
                    fallbackOptions.Endpoint,
                    fallbackOptions.Model,
                    fallbackOptions.ApiKey,
                    "Ai:Fallback")
                : null;

            return new GameMasterClients(primary, fallback);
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
        services.AddSingleton<ICanonDocumentEmbedder>(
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
        services.AddSingleton<ICanonQueryEmbedder>(
            _ => new EmbeddingGemmaCanonEmbedder(embeddingOptions));
        services.AddScoped<ICanonChunkSearchStore, PgVectorCanonChunkSearchStore>();

        return services;
    }

    private static NpgsqlDataSource CreateCanonDataSource(string connectionString)
    {
        return new NpgsqlDataSourceBuilder(connectionString).Build();
    }

    private static IChatClient CreateChatClient(
        string? endpoint,
        string? model,
        string? apiKey,
        string sectionName)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new InvalidOperationException(
                $"{sectionName}:Endpoint is required for the game master.");
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException(
                $"{sectionName}:Model is required for the game master.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                $"{sectionName}:ApiKey is required for the game master.");
        }

        var client = new OpenAIClient(
            new ApiKeyCredential(apiKey),
            new OpenAIClientOptions
            {
                Endpoint = new Uri(endpoint, UriKind.Absolute)
            });

        return client.GetChatClient(model)
            .AsIChatClient()
            .AsBuilder()
            .UseOpenTelemetry(sourceName: ChatClientGameMaster.ActivitySourceName)
            .Build();
    }

    internal static AiFallbackOptions? ParseFallbackOptions(IConfigurationSection section)
    {
        var endpoint = section["Endpoint"];
        var model = section["Model"];
        var apiKey = section["ApiKey"];
        var inputCost = section["InputCostPerMillionTokens"];
        var outputCost = section["OutputCostPerMillionTokens"];
        var hasAnySetting = !string.IsNullOrWhiteSpace(endpoint)
            || !string.IsNullOrWhiteSpace(model)
            || !string.IsNullOrWhiteSpace(apiKey)
            || !string.IsNullOrWhiteSpace(inputCost)
            || !string.IsNullOrWhiteSpace(outputCost);

        if (!hasAnySetting)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(endpoint)
            || string.IsNullOrWhiteSpace(model)
            || string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Ai:Fallback:Endpoint, Ai:Fallback:Model and Ai:Fallback:ApiKey are required together.");
        }

        return new AiFallbackOptions
        {
            Endpoint = endpoint,
            Model = model,
            ApiKey = apiKey,
            InputCostPerMillionTokens = ParseCost(
                inputCost,
                "Ai:Fallback:InputCostPerMillionTokens"),
            OutputCostPerMillionTokens = ParseCost(
                outputCost,
                "Ai:Fallback:OutputCostPerMillionTokens")
        };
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
