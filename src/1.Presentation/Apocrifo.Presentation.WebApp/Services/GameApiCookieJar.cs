using System.Net;

using Microsoft.Extensions.Options;

namespace Apocrifo.Presentation.WebApp.Services;

public sealed class GameApiCookieJar
{
    private readonly CookieContainer _container = new();
    private readonly Uri _baseUri;

    public GameApiCookieJar(IOptions<GameApiOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _baseUri = new Uri(options.Value.BaseUrl, UriKind.Absolute);
    }

    public CookieContainer Container => _container;

    public void SeedSession(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var cookie = new Cookie(
            WebAppSessionCookie.ApiCookieName,
            token,
            "/",
            _baseUri.Host)
        {
            HttpOnly = true,
            Secure = _baseUri.Scheme == Uri.UriSchemeHttps
        };

        _container.Add(_baseUri, cookie);
    }

    public string? ReadSessionToken()
    {
        return _container.GetCookies(_baseUri)[WebAppSessionCookie.ApiCookieName]?.Value;
    }
}
