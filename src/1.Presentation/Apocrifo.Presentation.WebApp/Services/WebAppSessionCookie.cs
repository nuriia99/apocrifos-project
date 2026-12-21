using Microsoft.AspNetCore.Http;

namespace Apocrifo.Presentation.WebApp.Services;

public static class WebAppSessionCookie
{
    public const string Name = "apocrifo.webapp.session";
    public const string ApiCookieName = "apocrifo.session";

    public static void Set(HttpResponse response, string token, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        response.Cookies.Append(
            Name,
            token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = response.HttpContext.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/",
                MaxAge = lifetime,
                IsEssential = true
            });
    }

    public static string? Read(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return request.Cookies.TryGetValue(Name, out var token) ? token : null;
    }
}
