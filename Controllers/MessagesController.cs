using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// The inbox for the public contact form: reception (admin, staff) reads messages and marks them handled.
[Authorize(Roles = "admin,staff")]
// Private page: tell the browser not to keep a copy (Cache-Control: no-store), so pressing Back
// after logging out asks the server again and gets the login page instead of the old page.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MessagesController : Controller
{
    private readonly AppDbContext _db;

    public MessagesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /Messages?show=unhandled&page=1&pageSize=10
    [HttpGet]
    public async Task<IActionResult> Index(string? show, int page = 1, string? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        if (!MessageListViewModel.ShowOptions.Contains(show))
        {
            show = "unhandled";
        }
        var size = Paging.ParsePageSize(pageSize); // clamped to 1..100, see Paging

        IQueryable<ContactMessage> query = _db.ContactMessages;
        if (show == "unhandled") query = query.Where(m => !m.IsHandled);
        if (show == "handled") query = query.Where(m => m.IsHandled);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)size));
        page = Math.Clamp(page, 1, totalPages);

        var messages = await query
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id) // newest first
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return View(new MessageListViewModel
        {
            Show = show!,
            Messages = messages,
            Page = page,
            PageSize = size,
            TotalPages = totalPages,
            TotalCount = totalCount,
        });
    }

    // POST /Messages/MarkHandled/5   (form field "returnUrl" = the page to go back to)
    [HttpPost]
    public async Task<IActionResult> MarkHandled(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var message = await _db.ContactMessages.FindAsync([id], cancellationToken);
        if (message == null)
        {
            return NotFound();
        }

        message.IsHandled = true;
        await _db.SaveChangesAsync(cancellationToken);
        TempData["Status"] = "Message marked as handled.";

        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }
}
