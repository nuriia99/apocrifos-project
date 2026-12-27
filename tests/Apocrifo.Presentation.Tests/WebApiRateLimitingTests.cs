using System.Net;
using System.Reflection;

using Apocrifo.Application.Contracts;
using Apocrifo.Presentation.WebApi.Controllers;
using Apocrifo.Presentation.WebApi.Extensions;
using Apocrifo.Presentation.WebApi.Security;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class WebApiRateLimitingTests
{
    [Fact]
    public void ResolveIpPartitionKey_uses_remote_ip()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

        RateLimitingExtensions.ResolveIpPartitionKey(context)
            .Should().Be("203.0.113.10");
    }

    [Fact]
    public void ResolveIpPartitionKey_falls_back_to_unknown()
    {
        var context = new DefaultHttpContext();

        RateLimitingExtensions.ResolveIpPartitionKey(context)
            .Should().Be("unknown");
    }

    [Fact]
    public void ResolveSessionPartitionKey_uses_the_hashed_session_cookie()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");
        context.Request.Headers.Cookie = $"{SessionCookie.Name}=raw-token";

        var key = RateLimitingExtensions.ResolveSessionPartitionKey(
            context,
            new StubTokenService());

        key.Should().Be("session:hashed-token");
    }

    [Fact]
    public void ResolveSessionPartitionKey_falls_back_to_ip_without_cookie()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

        RateLimitingExtensions.ResolveSessionPartitionKey(context, new StubTokenService())
            .Should().Be("ip:203.0.113.10");
    }

    [Fact]
    public void Start_uses_the_ip_rate_limit_policy()
    {
        PolicyFor(nameof(SessionsController.Start))
            .Should().Be(RateLimitingExtensions.SessionPolicy);
    }

    [Theory]
    [InlineData(nameof(SessionsController.GetCurrent))]
    [InlineData(nameof(SessionsController.Play))]
    [InlineData(nameof(SessionsController.PlayFreeAction))]
    public void Session_actions_use_the_session_rate_limit_policy(string methodName)
    {
        PolicyFor(methodName)
            .Should().Be(RateLimitingExtensions.SessionActionPolicy);
    }

    private static string? PolicyFor(string methodName)
    {
        var method = typeof(SessionsController).GetMethod(methodName);
        return method?
            .GetCustomAttribute<EnableRateLimitingAttribute>()?
            .PolicyName;
    }

    private sealed class StubTokenService : ISessionTokenService
    {
        public string CreateToken() => throw new NotSupportedException();

        public string HashToken(string token) => "hashed-token";
    }
}
