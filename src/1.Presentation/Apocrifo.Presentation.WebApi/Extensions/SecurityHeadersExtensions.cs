using Apocrifo.Presentation.WebApi.Security;

using Microsoft.AspNetCore.Builder;

namespace Apocrifo.Presentation.WebApi.Extensions;

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseApocrifoSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                SecurityHeaders.Apply(context.Response.Headers);
                return Task.CompletedTask;
            });

            await next(context);
        });
    }
}
