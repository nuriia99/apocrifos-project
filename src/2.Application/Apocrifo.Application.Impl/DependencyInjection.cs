using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl.Options;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Apocrifo.Application.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<GameSessionOptions>();
        services.AddOptions<CanonSearchOptions>().ValidateOnStart();
        services.AddOptions<CanonSearchCacheOptions>().ValidateOnStart();
        services.AddSingleton<IValidateOptions<CanonSearchOptions>, CanonSearchOptionsValidator>();
        services.AddSingleton<IValidateOptions<CanonSearchCacheOptions>, CanonSearchCacheOptionsValidator>();
        services.AddMemoryCache();
        services.AddOptions<MemoryCacheOptions>()
            .Configure<IOptions<CanonSearchCacheOptions>>((options, cacheOptions) =>
                options.SizeLimit = cacheOptions.Value.SizeLimit);
        services.AddSingleton<CanonSearchCache>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISessionTokenService, SessionTokenService>();
        services.AddScoped<StartSessionHandler>();
        services.AddScoped<GetSessionHandler>();
        services.AddScoped<PlayChoiceHandler>();
        services.AddScoped<PlayFreeActionHandler>();
        services.AddScoped<SearchCanonHandler>();
        services.AddScoped<ICanonSearcher>(serviceProvider => new CachedCanonSearcher(
            serviceProvider.GetRequiredService<SearchCanonHandler>(),
            serviceProvider.GetRequiredService<CanonSearchCache>()));

        return services;
    }
}
