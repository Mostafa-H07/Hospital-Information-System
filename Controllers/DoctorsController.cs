using System.Security.Claims;
using HospitalInformationSystem.Data;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// Doctor profiles: a public list and profile page, and editing for admin or the doctor themself.
public class DoctorsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public DoctorsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // GET /Doctors   (public)
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var doctors = await _db.Doctors.OrderBy(d => d.FullName).ToListAsync(cancellationToken);
        return View(doctors);
    }

    // GET /Doctors/Details/5   (public; admin and staff also see the upcoming appointment count)
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors
            .Include(d => d.Department)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (doctor == null)
        {
            return NotFound();
        }

        var model = new DoctorDetailsViewModel
        {
            Doctor = doctor,
            CanEdit = User.Identity?.IsAuthenticated == true && IsAdminOrOwner(doctor.UserId),
            ShowCalendarStatus = User.Identity?.IsAuthenticated == true && (User.IsInRole("staff") || IsAdminOrOwner(doctor.UserId)),
        };
        if (User.IsInRole("admin") || User.IsInRole("staff"))
        {
            // From the start of today, the same rows as the linked appointment list (?from=today),
            // so today's appointments still waiting to be completed are counted too.
            var todayUtc = DateTime.Today.ToUniversalTime();
            model.UpcomingAppointments = await _db.Appointments
                .CountAsync(a => a.DoctorId == id && a.Status == "booked" && a.VisitDatetime >= todayUtc, cancellationToken);
        }
        return View(model);
    }

    // GET /Doctors/MyProfile   (the "My profile" menu link of a doctor: goes to their own page)
    [HttpGet]
    [Authorize(Roles = "doctor")]
    public async Task<IActionResult> MyProfile(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var doctorId = await _db.Doctors
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (doctorId == null)
        {
            TempData["Error"] = "Your account isn't linked to a doctor profile.";
            return RedirectToAction("Index", "Appointments");
        }
        return RedirectToAction(nameof(Details), new { id = doctorId });
    }

    // GET /Doctors/Edit/5   (admin, or the doctor editing their own profile)
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors.FindAsync([id], cancellationToken);
        if (doctor == null)
        {
            return NotFound();
        }
        if (!IsAdminOrOwner(doctor.UserId))
        {
            return Forbid(); // the cookie handler shows the access-denied page
        }

        return View(new DoctorEditInput
        {
            Specialty = doctor.Specialty ?? "",
            Bio = doctor.Bio,
            FullName = doctor.FullName,
            CurrentPhotoPath = doctor.PhotoPath,
        });
    }

    // POST /Doctors/Edit/5
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Edit(int id, DoctorEditInput input, CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors.FindAsync([id], cancellationToken);
        if (doctor == null)
        {
            return NotFound();
        }
        if (!IsAdminOrOwner(doctor.UserId))
        {
            return Forbid();
        }
        input.FullName = doctor.FullName;
        input.CurrentPhotoPath = doctor.PhotoPath;

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        string? newPhotoPath = null;
        if (input.Photo != null)
        {
            newPhotoPath = await UploadedFiles.SaveDoctorPhotoAsync(input.Photo, ModelState, _env.WebRootPath, cancellationToken);
            if (newPhotoPath == null)
            {
                return View(input); // SaveDoctorPhotoAsync already added the error message
            }
        }

        doctor.Specialty = input.Specialty.Trim();
        doctor.Bio = string.IsNullOrWhiteSpace(input.Bio) ? null : input.Bio.Trim();
        var oldPhotoPath = newPhotoPath != null ? doctor.PhotoPath : null;
        if (newPhotoPath != null)
        {
            doctor.PhotoPath = newPhotoPath;
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Only after the save succeeded: the database no longer points to the old file.
        UploadedFiles.DeleteDoctorPhoto(oldPhotoPath, _env.WebRootPath);

        TempData["Status"] = "Profile updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Admin may edit any doctor. A doctor may edit only the profile linked to their own account:
    // doctors.user_id must be the logged-in user's id (from the login cookie).
    private bool IsAdminOrOwner(int? doctorUserId)
    {
        if (User.IsInRole("admin"))
        {
            return true;
        }
        return User.IsInRole("doctor") && doctorUserId != null && doctorUserId == CurrentUserId();
    }

    private int CurrentUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
