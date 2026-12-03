using Apocrifo.Presentation.WebApi.Controllers;

using FluentAssertions;

using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace Apocrifo.Presentation.Tests;

public sealed class HomeControllerTests
{
    [Fact]
    public void Index_should_return_the_home_view()
    {
        var controller = new HomeController();

        IActionResult result = controller.Index();

        result.Should().BeOfType<ViewResult>();
    }
}
