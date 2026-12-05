using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Application.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<StartSessionHandler>();
        services.AddScoped<PlayChoiceHandler>();

        return services;
    }
}
