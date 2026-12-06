using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Presentation.WebApi.Extensions;

public static class ForwardedHeadersExtensions
{
    public static IServiceCollection AddApocrifoForwardedHeaders(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            options.ForwardLimit = 1;
        });

        return services;
    }

    public static IApplicationBuilder UseApocrifoForwardedHeaders(this IApplicationBuilder app)
    {
        return app.UseForwardedHeaders();
    }
}
