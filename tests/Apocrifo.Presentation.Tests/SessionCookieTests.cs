using Apocrifo.Presentation.WebApi.Security;

using FluentAssertions;

using Microsoft.AspNetCore.Http;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class SessionCookieTests
{
    [Fact]
    public void Set_writes_a_hardened_cookie_over_https()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";

        SessionCookie.Set(context.Response, "token", TimeSpan.FromDays(7));

        var cookie = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        cookie.Should().Contain($"{SessionCookie.Name}=token");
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

        SessionCookie.Set(context.Response, "token", TimeSpan.FromDays(7));

        var cookie = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        cookie.Should().NotContain("secure");
    }

    [Fact]
    public void Read_returns_the_cookie_value()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{SessionCookie.Name}=token";

        var token = SessionCookie.Read(context.Request);

        token.Should().Be("token");
    }

    [Fact]
    public void Read_returns_null_without_the_cookie()
    {
        var context = new DefaultHttpContext();

        var token = SessionCookie.Read(context.Request);

        token.Should().BeNull();
    }
}
