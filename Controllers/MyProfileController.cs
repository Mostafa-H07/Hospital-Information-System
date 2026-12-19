using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalInformationSystem.Controllers;

// The logged-in patient's own page. Only the "patient" role may open it.
[Authorize(Roles = "patient")]
public class MyProfileController : Controller
{
    // GET /MyProfile   (a placeholder: step 2 adds the real profile)
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
