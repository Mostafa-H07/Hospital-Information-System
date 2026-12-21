using HospitalInformationSystem.Calendar;
using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// Account management, for admins only: list all users and create staff or doctor accounts.
// There is deliberately no edit or delete (so an admin can't delete themselves either).
[Authorize(Roles = "admin")]
// Private page: tell the browser not to keep a copy (Cache-Control: no-store), so pressing Back
// after logging out asks the server again and gets the login page instead of the old page.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UsersController : Controller
{
    private readonly AppDbContext _db;
    private readonly GoogleCalendarSync _calendar;

    public UsersController(AppDbContext db, GoogleCalendarSync calendar)
    {
        _db = db;
        _calendar = calendar;
    }

    // GET /Users
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // The two sub-queries find the patient or doctor row that points at this user (user_id).
        // EF turns them into sub-selects inside one SQL query.
        var users = await _db.Users
            .OrderBy(u => u.Role)
            .ThenBy(u => u.FullName)
            .Select(u => new UserListItem
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role,
                LinkedPatient = _db.Patients.Where(p => p.UserId == u.Id).Select(p => p.FullName).FirstOrDefault(),
                LinkedDoctor = _db.Doctors.Where(d => d.UserId == u.Id).Select(d => d.FullName).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return View(users);
    }

    // GET /Users/Create
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var input = new CreateUserInput { CalendarEnabled = _calendar.IsEnabled };
        input.Departments = await _db.Departments.OrderBy(d => d.Name).ToListAsync(cancellationToken);
        return View(input);
    }

    // POST /Users/Create
    [HttpPost]
    public async Task<IActionResult> Create(CreateUserInput input, CancellationToken cancellationToken)
    {
        // The view needs the drop-down again if we redisplay the form.
        input.Departments = await _db.Departments.OrderBy(d => d.Name).ToListAsync(cancellationToken);
        input.CalendarEnabled = _calendar.IsEnabled;

        if (!CreateUserInput.AllowedRoles.Contains(input.Role))
        {
            ModelState.AddModelError(nameof(CreateUserInput.Role), "Choose staff or doctor.");
        }
        var isDoctor = input.Role == "doctor";
        if (!isDoctor)
        {
            // The doctor fields are hidden for staff, but a hand-made POST could still send them:
            // throw them away, together with any validation errors they caused (e.g. a bad phone).
            input.Specialty = null;
            input.DepartmentId = null;
            input.Phone = null;
            input.Bio = null;
            input.CreateCalendar = false;
            foreach (var field in new[] { nameof(input.Specialty), nameof(input.DepartmentId), nameof(input.Phone), nameof(input.Bio), nameof(input.CreateCalendar) })
            {
                ModelState.Remove(field);
            }
        }
        if (isDoctor && string.IsNullOrWhiteSpace(input.Specialty))
        {
            ModelState.AddModelError(nameof(CreateUserInput.Specialty), "A doctor needs a specialty.");
        }
        // The schema supports several departments, but this phase implements the dental department
        // only. With just one department the form shows it as text (no drop-down), and the server
        // assigns it here, whatever was posted.
        if (isDoctor && input.Departments.Count == 1)
        {
            input.DepartmentId = input.Departments[0].Id;
        }
        if (isDoctor && input.DepartmentId != null && !input.Departments.Any(d => d.Id == input.DepartmentId))
        {
            ModelState.AddModelError(nameof(CreateUserInput.DepartmentId), "Choose a department from the list.");
        }
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var user = new User
        {
            FullName = input.FullName.Trim(),
            Email = input.Email.Trim().ToLower(),
            Role = input.Role,
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, input.Password);
        _db.Users.Add(user);

        Doctor? doctor = null;
        if (isDoctor)
        {
            // Setting the navigation property (User = user) links the two rows: EF inserts the user
            // first, then the doctor with doctors.user_id = the new user's id. SaveChanges runs both
            // INSERTs in one transaction, so we never get an account without its doctor row.
            doctor = new Doctor
            {
                FullName = user.FullName,
                Email = user.Email,
                Phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim(),
                Specialty = input.Specialty!.Trim(),
                DepartmentId = input.DepartmentId,
                Bio = string.IsNullOrWhiteSpace(input.Bio) ? null : input.Bio.Trim(),
                User = user,
            };
            _db.Doctors.Add(doctor);
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.UsersEmailUnique)
                                        || AppDbContext.IsUniqueViolation(ex, AppDbContext.DoctorsEmailUnique))
        {
            ModelState.AddModelError(nameof(CreateUserInput.Email), "An account or doctor with this email already exists.");
            return View(input);
        }

        // Google Calendar: the doctor is saved; now give them their own calendar (see
        // GoogleCalendarSync.CreateDoctorCalendarAsync for why the app creates it). If that fails, the
        // doctor still exists, just with calendar_id = NULL, and their bookings aren't synced.
        // The admin can untick "Create Google Calendar"; the doctor's profile has a button to create it later.
        if (doctor != null && _calendar.IsEnabled && input.CreateCalendar)
        {
            var calendarId = await _calendar.CreateDoctorCalendarAsync(doctor.FullName, doctor.Email);
            if (calendarId == null)
            {
                TempData["Warning"] = "Doctor account created, but their Google Calendar couldn't be created.";
                return RedirectToAction(nameof(Index));
            }
            doctor.CalendarId = calendarId;
            // CancellationToken.None: the calendar now exists in Google, so its id must be saved.
            await _db.SaveChangesAsync(CancellationToken.None);
            TempData["Status"] = "Doctor account created, with a Google Calendar for their appointments.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Status"] = isDoctor ? "Doctor account created." : "Staff account created.";
        return RedirectToAction(nameof(Index));
    }
}
