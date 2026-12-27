using System.Threading.RateLimiting;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Presentation.WebApp.Extensions;

public static class RateLimitingExtensions
{
    public const string SessionStartPolicy = "webapp-session-start";
    internal const int SessionStartPermitLimit = 10;
    internal static readonly TimeSpan SessionStartWindow = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddApocrifoRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    ((int)SessionStartWindow.TotalSeconds).ToString(
                        System.Globalization.CultureInfo.InvariantCulture);
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await context.HttpContext.Response.WriteAsync(
                    "Demasiados intentos. Vuelve a intentarlo más tarde.",
                    cancellationToken);
            };
            options.AddPolicy(
                SessionStartPolicy,
                context => RateLimitPartition.GetFixedWindowLimiter(
                    ResolveClientPartitionKey(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = SessionStartPermitLimit,
                        Window = SessionStartWindow,
                        QueueLimit = 0
                    }));
        });

        return services;
    }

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

    internal static string ResolveClientPartitionKey(HttpContext context)
    {
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
