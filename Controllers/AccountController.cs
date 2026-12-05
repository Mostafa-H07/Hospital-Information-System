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

// Login and logout. Uses attribute routes so the URLs are simply /login and /logout.
public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Patients");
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

        // Claims are the facts about the user stored inside the login cookie.
        // Views read them via User.Identity.Name, User.IsInRole("admin"), etc.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        // Only follow returnUrl if it points inside this site, otherwise a crafted
        // link could send the user to another website after logging in.
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Patients");
    }

    // POST (not a GET link) so another site can't log a user out with a simple link or image.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/login");
    }
}
