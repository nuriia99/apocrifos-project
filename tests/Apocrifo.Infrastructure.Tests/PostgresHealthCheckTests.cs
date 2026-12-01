using Apocrifo.Infrastructure.Impl.HealthChecks;

using FluentAssertions;

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class PostgresHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_should_be_degraded_when_connection_string_is_missing()
    {
        var healthCheck = new PostgresHealthCheck(Options.Create(new PostgresOptions()));
        var context = new HealthCheckContext();

        HealthCheckResult result = await healthCheck.CheckHealthAsync(
            context,
            TestContext.Current.CancellationToken);

        result.Status.Should().Be(HealthStatus.Degraded);
    }
}
