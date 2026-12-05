using System.Diagnostics;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace HospitalInformationSystem.Controllers;

public class HomeController : Controller
{
    // For now "/" just goes to the patient list (which sends you to /login if needed).
    // Phase 2 will replace this with a public home page.
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Patients");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
