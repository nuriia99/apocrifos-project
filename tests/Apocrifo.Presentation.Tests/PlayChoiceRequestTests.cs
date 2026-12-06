using System.ComponentModel.DataAnnotations;
using System.Reflection;

using Apocrifo.Presentation.Contracts;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class PlayChoiceRequestTests
{
    [Fact]
    public void ChoiceId_requires_the_constructor_parameter()
    {
        var parameter = typeof(PlayChoiceRequest)
            .GetConstructors()
            .Single()
            .GetParameters()
            .Single();

        parameter.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
    }
}
