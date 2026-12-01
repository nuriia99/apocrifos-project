using System.Reflection;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Domain.Tests;

public sealed class AssemblySmokeTests
{
    [Fact]
    public void Domain_assembly_should_load()
    {
        Assembly assembly = Assembly.Load("Apocrifo.Domain");

        assembly.GetName().Name.Should().Be("Apocrifo.Domain");
    }
}
