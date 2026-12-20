using Apocrifo.Infrastructure.Impl.Canon;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class EmptyCanonSearcherTests
{
    [Fact]
    public async Task SearchAsync_returns_no_results()
    {
        var result = await new EmptyCanonSearcher().SearchAsync(
            "tachones",
            5,
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }
}
