using Apocrifo.Presentation.WebApi.Security;
using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Microsoft.AspNetCore.Http;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class WebAppSessionCookieTests
{
    [Fact]
    public void Api_cookie_name_matches_the_webapi_cookie()
    {
        WebAppSessionCookie.ApiCookieName.Should().Be(SessionCookie.Name);
    }

    [Fact]
    public void Set_writes_a_hardened_cookie_over_https()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";

        WebAppSessionCookie.Set(context.Response, "token", TimeSpan.FromDays(7));

        var cookie = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        cookie.Should().Contain($"{WebAppSessionCookie.Name}=token");
        cookie.Should().Contain("httponly");
        cookie.Should().Contain("secure");
        cookie.Should().Contain("samesite=strict");
        cookie.Should().Contain("path=/");
        cookie.Should().Contain("max-age=604800");
    }

    [Fact]
    public void Set_does_not_mark_the_cookie_secure_over_http()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";

        WebAppSessionCookie.Set(context.Response, "token", TimeSpan.FromDays(7));

        var cookie = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        cookie.Should().NotContain("secure");
    }

    [Fact]
    public void Read_returns_the_cookie_value()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{WebAppSessionCookie.Name}=token";

        var token = WebAppSessionCookie.Read(context.Request);

        token.Should().Be("token");
    }

    [Fact]
    public void Read_returns_null_without_the_cookie()
    {
        var context = new DefaultHttpContext();

        var token = WebAppSessionCookie.Read(context.Request);

        token.Should().BeNull();
    }
}
