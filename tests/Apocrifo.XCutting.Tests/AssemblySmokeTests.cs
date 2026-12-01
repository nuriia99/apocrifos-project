using System.Reflection;

using FluentAssertions;

using Xunit;

namespace Apocrifo.XCutting.Tests;

public sealed class AssemblySmokeTests
{
    [Fact]
    public void XCutting_assembly_should_load()
    {
        Assembly assembly = Assembly.Load("Apocrifo.XCutting");

        assembly.GetName().Name.Should().Be("Apocrifo.XCutting");
    }
}
