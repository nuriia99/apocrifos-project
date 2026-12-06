using Apocrifo.Application.Impl;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class SessionTokenServiceTests
{
    private readonly SessionTokenService _service = new();

    [Fact]
    public void CreateToken_returns_a_256_bit_url_safe_token()
    {
        var token = _service.CreateToken();

        token.Should().MatchRegex("^[A-Za-z0-9_-]{43}$");
    }

    [Fact]
    public void CreateToken_returns_different_tokens()
    {
        var first = _service.CreateToken();
        var second = _service.CreateToken();

        first.Should().NotBe(second);
    }

    [Fact]
    public void HashToken_returns_a_sha256_hex_digest()
    {
        var hash = _service.HashToken("session-token");

        hash.Should().MatchRegex("^[0-9a-f]{64}$");
    }

    [Fact]
    public void HashToken_is_deterministic()
    {
        var first = _service.HashToken("session-token");
        var second = _service.HashToken("session-token");

        first.Should().Be(second);
    }

    [Fact]
    public void HashToken_rejects_an_empty_token()
    {
        var action = () => _service.HashToken(" ");

        action.Should().Throw<ArgumentException>();
    }
}
