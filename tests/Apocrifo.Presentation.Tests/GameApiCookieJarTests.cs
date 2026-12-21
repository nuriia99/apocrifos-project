using Apocrifo.Presentation.WebApp.Services;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class GameApiCookieJarTests
{
    [Fact]
    public void SeedSession_stores_a_cookie_that_can_be_read_back()
    {
        var jar = CreateJar("http://localhost:5080");

        jar.ReadSessionToken().Should().BeNull();

        jar.SeedSession("api-token");

        jar.ReadSessionToken().Should().Be("api-token");
        var cookie = jar.Container
            .GetCookies(new Uri("http://localhost:5080"))
            [WebAppSessionCookie.ApiCookieName];
        cookie.Should().NotBeNull();
        cookie!.HttpOnly.Should().BeTrue();
        cookie.Secure.Should().BeFalse();
    }

    [Fact]
    public void SeedSession_marks_the_api_cookie_secure_over_https()
    {
        var jar = CreateJar("https://api.example.test");

        jar.SeedSession("api-token");

        var cookie = jar.Container
            .GetCookies(new Uri("https://api.example.test"))
            [WebAppSessionCookie.ApiCookieName];
        cookie.Should().NotBeNull();
        cookie!.Secure.Should().BeTrue();
    }

    [Fact]
    public void SeedSession_rejects_empty_tokens()
    {
        var jar = CreateJar("http://localhost:5080");

        var act = () => jar.SeedSession("   ");

        act.Should().Throw<ArgumentException>();
    }

    private static GameApiCookieJar CreateJar(string baseUrl)
    {
        return new GameApiCookieJar(
            Options.Create(new GameApiOptions { BaseUrl = baseUrl }));
    }
}
