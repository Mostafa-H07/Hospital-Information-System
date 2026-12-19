using System.Diagnostics;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace HospitalInformationSystem.Controllers;

public class HomeController : Controller
{
    // For now "/" goes to /login, which sends a logged-in user on to their role's start page.
    // A later step replaces this with a public home page.
    public IActionResult Index()
    {
        return RedirectToAction("Login", "Account");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
