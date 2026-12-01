using System.Reflection;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class AssemblySmokeTests
{
    [Fact]
    public void Application_assembly_should_load()
    {
        Assembly assembly = Assembly.Load("Apocrifo.Application.Impl");

        assembly.GetName().Name.Should().Be("Apocrifo.Application.Impl");
    }
}
