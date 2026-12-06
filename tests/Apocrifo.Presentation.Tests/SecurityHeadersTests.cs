using Apocrifo.Presentation.WebApi.Security;

using FluentAssertions;

using Microsoft.AspNetCore.Http;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class SecurityHeadersTests
{
    [Fact]
    public void Apply_sets_the_expected_headers()
    {
        var headers = new HeaderDictionary();

        SecurityHeaders.Apply(headers);

        headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        headers["X-Frame-Options"].ToString().Should().Be("DENY");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers["Content-Security-Policy"].ToString().Should().Contain("default-src 'self'");
        headers["Strict-Transport-Security"].ToString().Should().Contain("max-age=31536000");
    }
}
