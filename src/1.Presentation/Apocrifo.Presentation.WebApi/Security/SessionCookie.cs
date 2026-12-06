using Microsoft.AspNetCore.Http;

namespace Apocrifo.Presentation.WebApi.Security;

public static class SessionCookie
{
    public const string Name = "apocrifo.session";

    public static void Set(HttpResponse response, string token, TimeSpan lifetime)
    {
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
        return request.Cookies.TryGetValue(Name, out var token) ? token : null;
    }
}
