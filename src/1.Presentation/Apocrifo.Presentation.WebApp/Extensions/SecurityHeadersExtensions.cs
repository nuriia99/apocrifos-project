using System.Security.Cryptography;

using Apocrifo.Presentation.WebApp.Security;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Apocrifo.Presentation.WebApp.Extensions;

public static class SecurityHeadersExtensions
{
    public const string NonceItemKey = "apocrifo.csp.nonce";

    public static IApplicationBuilder UseApocrifoSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
            context.Items[NonceItemKey] = nonce;
            WebAppSecurityHeaders.Apply(context.Response.Headers, nonce);

            context.Response.OnStarting(() =>
            {
                WebAppSecurityHeaders.Apply(context.Response.Headers, nonce);
                return Task.CompletedTask;
            });

            await next(context);
        });
    }
}
