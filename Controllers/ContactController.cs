using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalInformationSystem.Controllers;

// The public contact form. Messages are saved in contact_messages and read by staff at /Messages.
[AllowAnonymous]
public class ContactController : Controller
{
    private readonly AppDbContext _db;

    public ContactController(AppDbContext db)
    {
        _db = db;
    }

    // GET /Contact
    [HttpGet]
    public IActionResult Index()
    {
        return View(new ContactInput());
    }

    // POST /Contact
    [HttpPost]
    public async Task<IActionResult> Index(ContactInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        _db.ContactMessages.Add(new ContactMessage
        {
            FullName = input.FullName.Trim(),
            Email = input.Email.Trim().ToLower(), // schema.sql: CHECK (email = lower(email))
            Phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim(),
            Subject = input.Subject.Trim(),
            Message = input.Message.Trim(),
        });
        await _db.SaveChangesAsync(cancellationToken);

        // Post-Redirect-Get: refreshing the thank-you page doesn't send the message twice.
        return RedirectToAction(nameof(Thanks));
    }

    // GET /Contact/Thanks
    [HttpGet]
    public IActionResult Thanks()
    {
        return View();
    }
}
