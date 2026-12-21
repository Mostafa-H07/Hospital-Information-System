using System.Security.Claims;
using HospitalInformationSystem.Data;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// The logged-in patient's own profile. Only the "patient" role may open it, and it only ever
// shows the patient linked to the logged-in account (patients.user_id), never one from the URL.
[Authorize(Roles = "patient")]
// Private page: tell the browser not to keep a copy (Cache-Control: no-store), so pressing Back
// after logging out asks the server again and gets the login page instead of the old page.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MyProfileController : Controller
{
    private readonly AppDbContext _db;

    public MyProfileController(AppDbContext db)
    {
        _db = db;
    }

    // GET /MyProfile
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var patient = await _db.Patients.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (patient == null)
        {
            return View("NotLinked");
        }

        // Same data and partial view as /Patients/Details, with every staff control switched off
        // (CanManage and CanUpload stay false): no edit, booking, cancelling or uploading.
        var model = await PatientProfileViewModel.LoadAsync(_db, patient, cancellationToken);
        return View(model);
    }
}
