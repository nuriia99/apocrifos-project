using Apocrifo.Presentation.WebApp.Extensions;
using Apocrifo.Presentation.WebApp.Security;

using FluentAssertions;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class WebAppSecurityHeadersTests
{
    [Fact]
    public void Apply_sets_the_expected_headers_with_a_nonce()
    {
        var headers = new HeaderDictionary();

        WebAppSecurityHeaders.Apply(headers, "test-nonce");

        headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        headers["X-Frame-Options"].ToString().Should().Be("DENY");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers["Cross-Origin-Opener-Policy"].ToString().Should().Be("same-origin");
        headers["Cross-Origin-Resource-Policy"].ToString().Should().Be("same-origin");
        var csp = headers[WebAppSecurityHeaders.ContentSecurityPolicyHeader].ToString();
        csp.Should().Contain("default-src 'self'");
        csp.Should().Contain("script-src 'self' 'nonce-test-nonce'");
        csp.Should().Contain("connect-src 'self'");
        csp.Should().Contain("frame-ancestors 'none'");
    }

    [Fact]
    public void Apply_without_nonce_keeps_script_sources_at_self()
    {
        var headers = new HeaderDictionary();

        WebAppSecurityHeaders.Apply(headers);

        headers[WebAppSecurityHeaders.ContentSecurityPolicyHeader].ToString()
            .Should().Contain("script-src 'self'")
            .And.NotContain("'nonce-");
    }

    [Fact]
    public async Task Middleware_generates_a_nonce_and_applies_headers()
    {
        var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
        app.UseApocrifoSecurityHeaders();
        app.Run(_ => Task.CompletedTask);
        var pipeline = app.Build();
        var context = new DefaultHttpContext
        {
            Response = { Body = new MemoryStream() }
        };

        await pipeline(context);
        await context.Response.StartAsync(TestContext.Current.CancellationToken);

        var nonce = context.Items[SecurityHeadersExtensions.NonceItemKey] as string;
        nonce.Should().NotBeNullOrWhiteSpace();
        context.Response.Headers[WebAppSecurityHeaders.ContentSecurityPolicyHeader]
            .ToString()
            .Should().Contain($"'nonce-{nonce}'");
        context.Response.Headers["X-Frame-Options"].ToString().Should().Be("DENY");
    }
}
