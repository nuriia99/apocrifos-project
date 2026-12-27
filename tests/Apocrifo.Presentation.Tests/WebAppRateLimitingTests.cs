using System.Net;
using System.Reflection;

using Apocrifo.Presentation.WebApp.Controllers;
using Apocrifo.Presentation.WebApp.Extensions;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class WebAppRateLimitingTests
{
    [Fact]
    public void ResolveClientPartitionKey_uses_remote_ip()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

        RateLimitingExtensions.ResolveClientPartitionKey(context)
            .Should().Be("203.0.113.10");
    }

    [Fact]
    public void ResolveClientPartitionKey_falls_back_to_unknown()
    {
        var context = new DefaultHttpContext();

        RateLimitingExtensions.ResolveClientPartitionKey(context)
            .Should().Be("unknown");
    }

    [Fact]
    public void SessionController_uses_the_session_start_rate_limit_policy()
    {
        var attribute = typeof(SessionController)
            .GetCustomAttribute<EnableRateLimitingAttribute>();

        attribute.Should().NotBeNull();
        attribute!.PolicyName.Should().Be(RateLimitingExtensions.SessionStartPolicy);
    }
}
