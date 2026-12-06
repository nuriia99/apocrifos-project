using Apocrifo.Presentation.Contracts;
using Apocrifo.Presentation.WebApi.Controllers;

using FluentAssertions;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class AntiforgeryControllerTests
{
    [Fact]
    public void GetToken_returns_the_request_token()
    {
        var controller = new AntiforgeryController(new FakeAntiforgery())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var result = controller.GetToken();

        var response = result.Should().BeOfType<OkObjectResult>()
            .Subject.Value.Should().BeOfType<AntiforgeryTokenResponse>().Subject;
        response.Token.Should().Be("request-token");
    }

    private sealed class FakeAntiforgery : IAntiforgery
    {
        private static readonly AntiforgeryTokenSet Tokens =
            new("request-token", "cookie-token", "form", "header");

        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
        {
            return Tokens;
        }

        public AntiforgeryTokenSet GetTokens(HttpContext httpContext)
        {
            return Tokens;
        }

        public Task<bool> IsRequestValidAsync(HttpContext httpContext)
        {
            return Task.FromResult(true);
        }

        public Task ValidateRequestAsync(HttpContext httpContext)
        {
            return Task.CompletedTask;
        }

        public void SetCookieTokenAndHeader(HttpContext httpContext)
        {
        }
    }
}
