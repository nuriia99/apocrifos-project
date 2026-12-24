using Apocrifo.Infrastructure.Impl.Persistence;

using FluentAssertions;

using Npgsql;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class NeonConnectionStringTests
{
    [Fact]
    public void Normalize_converts_a_neon_url_to_npgsql_format()
    {
        const string url =
            "postgresql://neondb_owner:npg_secret%21@ep-test-pooler.eu-central-1.aws.neon.tech"
            + "/neondb?sslmode=require&channel_binding=require";

        var normalized = NeonConnectionString.Normalize(url);

        var builder = new NpgsqlConnectionStringBuilder(normalized);
        builder.Host.Should().Be("ep-test-pooler.eu-central-1.aws.neon.tech");
        builder.Port.Should().Be(5432);
        builder.Database.Should().Be("neondb");
        builder.Username.Should().Be("neondb_owner");
        builder.Password.Should().Be("npg_secret!");
        builder.SslMode.Should().Be(SslMode.Require);
        builder.ChannelBinding.Should().Be(ChannelBinding.Require);
    }

    [Fact]
    public void Normalize_defaults_port_and_ssl_mode()
    {
        var normalized = NeonConnectionString.Normalize(
            "postgres://user:pass@db.example.test/app");

        var builder = new NpgsqlConnectionStringBuilder(normalized);
        builder.Host.Should().Be("db.example.test");
        builder.Port.Should().Be(5432);
        builder.Database.Should().Be("app");
        builder.Username.Should().Be("user");
        builder.Password.Should().Be("pass");
        builder.SslMode.Should().Be(SslMode.Require);
    }

    [Fact]
    public void Normalize_keeps_a_key_value_string_unchanged()
    {
        const string value = "Host=db.example.test;Database=app;Username=user;Password=pass";

        NeonConnectionString.Normalize(value).Should().Be(value);
    }

    [Fact]
    public void Normalize_accepts_quoted_or_prefixed_urls()
    {
        const string url = "postgresql://user:pass@ep-test.neon.tech/neondb?sslmode=require";

        var quoted = NeonConnectionString.Normalize($"\"{url}\"");
        var prefixed = NeonConnectionString.Normalize($"psql '{url}'");

        var quotedBuilder = new NpgsqlConnectionStringBuilder(quoted);
        var prefixedBuilder = new NpgsqlConnectionStringBuilder(prefixed);
        quotedBuilder.Host.Should().Be("ep-test.neon.tech");
        prefixedBuilder.Host.Should().Be("ep-test.neon.tech");
        prefixedBuilder.Database.Should().Be("neondb");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-connection-string")]
    [InlineData("postgresql://localhost/app")]
    [InlineData("postgresql://user:pass@host/app?sslmode=unknown")]
    public void Normalize_rejects_invalid_values(string value)
    {
        var action = () => NeonConnectionString.Normalize(value);

        action.Should().Throw<ArgumentException>();
    }
}
