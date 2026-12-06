using System.Reflection;

using FluentAssertions;

using NetArchTest.Rules;

using Xunit;

namespace Apocrifo.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = Load("Apocrifo.Domain");
    private static readonly Assembly XCutting = Load("Apocrifo.XCutting");
    private static readonly Assembly ApplicationContracts = Load("Apocrifo.Application.Contracts");
    private static readonly Assembly ApplicationImpl = Load("Apocrifo.Application.Impl");
    private static readonly Assembly Infrastructure = Load("Apocrifo.Infrastructure.Impl");
    private static readonly Assembly PresentationContracts = Load("Apocrifo.Presentation.Contracts");
    private static readonly Assembly WebApi = Load("Apocrifo.Presentation.WebApi");
    private static readonly Assembly WebApp = Load("Apocrifo.Presentation.WebApp");

    [Fact]
    public void Domain_should_not_depend_on_outer_layers()
    {
        AssertNoDependency(Domain, "Apocrifo.Application", "Apocrifo.Infrastructure", "Apocrifo.Presentation");
    }

    [Fact]
    public void Domain_should_not_depend_on_infrastructure_frameworks()
    {
        AssertNoDependency(Domain, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore");
    }

    [Fact]
    public void XCutting_should_not_depend_on_any_apocrifo_project()
    {
        AssertNoDependency(XCutting, "Apocrifo.Domain", "Apocrifo.Application", "Apocrifo.Infrastructure", "Apocrifo.Presentation");
    }

    [Fact]
    public void ApplicationContracts_should_not_depend_on_implementation_or_outer_layers()
    {
        AssertNoDependency(ApplicationContracts, "Apocrifo.Application.Impl", "Apocrifo.Infrastructure", "Apocrifo.Presentation");
    }

    [Fact]
    public void ApplicationImpl_should_not_depend_on_infrastructure_or_presentation()
    {
        AssertNoDependency(ApplicationImpl, "Apocrifo.Infrastructure", "Apocrifo.Presentation");
    }

    [Fact]
    public void Infrastructure_should_not_depend_on_presentation()
    {
        AssertNoDependency(Infrastructure, "Apocrifo.Presentation");
    }

    [Fact]
    public void PresentationContracts_should_not_depend_on_infrastructure_or_application_impl()
    {
        AssertNoDependency(PresentationContracts, "Apocrifo.Infrastructure", "Apocrifo.Application.Impl");
    }

    [Fact]
    public void WebApp_should_not_depend_on_application_infrastructure_or_webapi()
    {
        AssertNoDependency(
            WebApp,
            "Apocrifo.Application",
            "Apocrifo.Infrastructure",
            "Apocrifo.Presentation.WebApi");
    }

    [Fact]
    public void Production_assemblies_should_load()
    {
        Assembly[] assemblies = [Domain, XCutting, ApplicationContracts, ApplicationImpl, Infrastructure, PresentationContracts, WebApi, WebApp];

        assemblies.Should().HaveCount(8);
        assemblies.Should().OnlyContain(assembly => assembly.GetName().Name!.StartsWith("Apocrifo.", StringComparison.Ordinal));
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbiddenNamespaces)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenNamespaces)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "tipos con dependencias prohibidas: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    private static Assembly Load(string name)
    {
        return Assembly.Load(new AssemblyName(name));
    }
}
