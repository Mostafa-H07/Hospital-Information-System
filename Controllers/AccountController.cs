using System.Security.Claims;
using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// Login, logout, patient self-registration and the access-denied page.
// Uses attribute routes so the URLs are simply /login, /logout, /register and /access-denied.
public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AccountController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToHome(User.FindFirstValue(ClaimTypes.Role));
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginInput());
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        // Emails are always stored in lower case (schema.sql enforces it with a CHECK),
        // so lower-casing what the user typed makes the login case-insensitive.
        var email = input.Email.Trim().ToLower();
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

        var passwordOk = user != null
            && new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, input.Password)
               != PasswordVerificationResult.Failed;

        if (user == null || !passwordOk)
        {
            // One message for both cases, so the form doesn't reveal which emails have accounts.
            ModelState.AddModelError("", "Email or password is incorrect.");
            return View(input);
        }

        await SignInAsync(user);

        // Only follow returnUrl if it points inside this site, otherwise a crafted
        // link could send the user to another website after logging in.
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToHome(user.Role);
    }

    // POST (not a GET link) so another site can't log a user out with a simple link or image.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/login");
    }

    // GET /register   (public: patients create their own account here)
    [HttpGet("register")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToHome(User.FindFirstValue(ClaimTypes.Role));
        }
        return View(new RegisterInput());
    }

    // POST /register
    // Creates a "patient" account and links it to a patient row: an existing one with the same
    // email that staff registered earlier (and that has no account yet), or a new one.
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterInput input, CancellationToken cancellationToken)
    {
        if (input.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(RegisterInput.DateOfBirth), "Date of birth can't be in the future.");
        }
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        string? photoPath = null;
        if (input.Photo != null)
        {
            photoPath = await UploadedFiles.SavePatientPhotoAsync(input.Photo, ModelState, _env.WebRootPath, cancellationToken);
            if (photoPath == null)
            {
                return View(input); // SavePatientPhotoAsync already added the error message
            }
        }

        var email = input.Email.Trim().ToLower();
        var user = new User { FullName = input.FullName.Trim(), Email = email, Role = "patient" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, input.Password);

        // The account and the patient row are saved in ONE transaction: if the second step
        // fails, the first is undone too, so we never end up with an account without a patient.
        // (Leaving the using block without CommitAsync rolls the transaction back.)
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Step 1: the users row. Fails here with a UNIQUE violation if the email has an account.
            _db.Users.Add(user);
            await _db.SaveChangesAsync(cancellationToken);

            // Step 2: link to the patient staff registered earlier, or create a new patient.
            var patient = await _db.Patients.SingleOrDefaultAsync(p => p.Email == email, cancellationToken);
            if (patient == null)
            {
                _db.Patients.Add(new Patient
                {
                    FullName = user.FullName,
                    DateOfBirth = input.DateOfBirth!.Value,
                    Email = email,
                    Phone = input.Phone.Trim(),
                    PhotoPath = photoPath,
                    UserId = user.Id,
                });
            }
            else if (patient.UserId == null)
            {
                // Link instead of creating a duplicate. We keep the details staff entered;
                // the new photo is only used if the record has none.
                patient.UserId = user.Id;
                if (patient.PhotoPath == null)
                {
                    patient.PhotoPath = photoPath;
                }
                else
                {
                    UploadedFiles.DeletePatientPhoto(photoPath, _env.WebRootPath);
                }
            }
            else
            {
                // This patient record already belongs to another account.
                UploadedFiles.DeletePatientPhoto(photoPath, _env.WebRootPath);
                ModelState.AddModelError(nameof(RegisterInput.Email), "An account with this email already exists.");
                return View(input);
            }

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.UsersEmailUnique)
                                        || AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientsEmailUnique))
        {
            UploadedFiles.DeletePatientPhoto(photoPath, _env.WebRootPath);
            ModelState.AddModelError(nameof(RegisterInput.Email), "An account with this email already exists.");
            return View(input);
        }

        await SignInAsync(user);
        TempData["Status"] = "Welcome! Your account has been created.";
        return RedirectToHome(user.Role);
    }

    // GET /access-denied   (Program.cs sends logged-in users here when their role isn't allowed)
    [HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // Writes the login cookie. Claims are the facts about the user stored inside the cookie.
    // Views read them via User.Identity.Name, User.IsInRole("admin"), etc., and
    // [Authorize(Roles = "...")] compares the Role claim with the roles it allows.
    private async Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    // Each role's start page after logging in.
    private IActionResult RedirectToHome(string? role)
    {
        if (role == "patient")
        {
            return RedirectToAction("Index", "MyProfile");
        }
        if (role == "doctor")
        {
            return RedirectToAction("Index", "Appointments"); // their own appointments, from today
        }
        return RedirectToAction("Index", "Patients"); // admin and staff
    }
}
