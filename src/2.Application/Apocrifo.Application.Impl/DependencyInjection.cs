using Apocrifo.Application.Contracts;

using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Application.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<GameSessionOptions>();
        services.AddMemoryCache(options => options.SizeLimit = CanonSearchCache.SizeLimit);
        services.AddSingleton<CanonSearchCache>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISessionTokenService, SessionTokenService>();
        services.AddScoped<StartSessionHandler>();
        services.AddScoped<GetSessionHandler>();
        services.AddScoped<PlayChoiceHandler>();
        services.AddScoped<PlayFreeActionHandler>();

        return services;
    }
}
