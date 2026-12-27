using System.Threading.RateLimiting;

using Apocrifo.Application.Contracts;
using Apocrifo.Presentation.WebApi.Security;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Presentation.WebApi.Extensions;

public static class RateLimitingExtensions
{
    public const string SessionPolicy = "sessions";
    public const string SessionActionPolicy = "session-actions";

    private const int PermitLimit = 30;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddApocrifoRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(
                SessionPolicy,
                context => RateLimitPartition.GetFixedWindowLimiter(
                    ResolveIpPartitionKey(context),
                    _ => CreateLimiterOptions()));
            options.AddPolicy(
                SessionActionPolicy,
                context => RateLimitPartition.GetFixedWindowLimiter(
                    ResolveSessionPartitionKey(
                        context,
                        context.RequestServices.GetRequiredService<ISessionTokenService>()),
                    _ => CreateLimiterOptions()));
        });

        return services;
    }

    internal static string ResolveIpPartitionKey(HttpContext context)
    {
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    internal static string ResolveSessionPartitionKey(
        HttpContext context,
        ISessionTokenService tokens)
    {
        var token = SessionCookie.Read(context.Request);
        return string.IsNullOrWhiteSpace(token)
            ? $"ip:{ResolveIpPartitionKey(context)}"
            : $"session:{tokens.HashToken(token)}";
    }

    private static FixedWindowRateLimiterOptions CreateLimiterOptions()
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = PermitLimit,
            Window = Window,
            QueueLimit = 0
        };
    }
}
