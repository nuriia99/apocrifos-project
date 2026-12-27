using Microsoft.AspNetCore.Http;

namespace Apocrifo.Presentation.WebApp.Security;

public static class WebAppSecurityHeaders
{
    public const string ContentSecurityPolicyHeader = "Content-Security-Policy";

    public static void Apply(IHeaderDictionary headers, string? scriptNonce = null)
    {
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers["X-Frame-Options"] = "DENY";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers[ContentSecurityPolicyHeader] = BuildContentSecurityPolicy(scriptNonce);
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        headers["X-Permitted-Cross-Domain-Policies"] = "none";
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    }

    internal static string BuildContentSecurityPolicy(string? scriptNonce)
    {
        var scriptSources = string.IsNullOrWhiteSpace(scriptNonce)
            ? "'self'"
            : $"'self' 'nonce-{scriptNonce}'";

        return "default-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; "
            + "img-src 'self' data:; style-src 'self'; font-src 'self'; "
            + $"script-src {scriptSources}; connect-src 'self'; object-src 'none'";
    }
}
