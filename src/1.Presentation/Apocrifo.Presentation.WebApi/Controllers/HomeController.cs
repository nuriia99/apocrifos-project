using Microsoft.AspNetCore.Mvc;

namespace Apocrifo.Presentation.WebApi.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        return View();
    }
}
