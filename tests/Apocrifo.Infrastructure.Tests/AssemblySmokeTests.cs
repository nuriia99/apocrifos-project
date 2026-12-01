using System.Reflection;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class AssemblySmokeTests
{
    [Fact]
    public void Infrastructure_assembly_should_load()
    {
        Assembly assembly = Assembly.Load("Apocrifo.Infrastructure.Impl");

        assembly.GetName().Name.Should().Be("Apocrifo.Infrastructure.Impl");
    }
}
