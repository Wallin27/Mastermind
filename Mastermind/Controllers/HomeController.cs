using Microsoft.AspNetCore.Mvc;

namespace Mastermind.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
