using System.Security.Claims;
using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// Patient files (x-rays, reports, referrals): upload, download and delete.
// The files are medical records, so they are stored in App_Data/patient-files/, OUTSIDE wwwroot.
// [Authorize] on the class: you must be logged in for every action; each action adds its own rule.
[Authorize]
// Private page: tell the browser not to keep a copy (Cache-Control: no-store), so pressing Back
// after logging out asks the server again and gets the login page instead of the old page.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PatientFilesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public PatientFilesController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // POST /PatientFiles/Upload   (from the upload form on the patient profile)
    // The form's fields are named Upload.Category, Upload.File, ...: the parameter name "upload"
    // tells MVC to bind them by that prefix.
    [HttpPost]
    [Authorize(Roles = "admin,staff,doctor")]
    public async Task<IActionResult> Upload(PatientFileInput upload, CancellationToken cancellationToken)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == upload.PatientId, cancellationToken))
        {
            return NotFound();
        }

        if (!PatientFileInput.Categories.ContainsKey(upload.Category))
        {
            ModelState.AddModelError("Upload.Category", "Choose a category from the list.");
        }
        if (upload.File == null)
        {
            ModelState.AddModelError("Upload.File", "Please choose a file.");
        }

        string? storedName = null;
        if (ModelState.IsValid)
        {
            storedName = await UploadedFiles.SavePatientFileAsync(upload.File!, ModelState, "Upload.File",
                _env.ContentRootPath, cancellationToken);
        }
        if (storedName == null)
        {
            // The form lives on the profile page, so we go back there and show what was wrong.
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction("Details", "Patients", new { id = upload.PatientId });
        }

        var originalName = Path.GetFileName(upload.File!.FileName);
        _db.PatientFiles.Add(new PatientFile
        {
            PatientId = upload.PatientId,
            UploadedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            Category = upload.Category,
            FilePath = storedName,
            OriginalName = originalName.Length > 255 ? originalName[..255] : originalName,
            Description = string.IsNullOrWhiteSpace(upload.Description) ? null : upload.Description.Trim(),
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            UploadedFiles.DeletePatientFile(storedName, _env.ContentRootPath); // don't keep a file without its row
            throw;
        }

        TempData["Status"] = $"File \"{originalName}\" uploaded.";
        return RedirectToAction("Details", "Patients", new { id = upload.PatientId });
    }

    // GET /PatientFiles/Download/5
    // Who may download: admin, staff and doctors, or the patient the file belongs to.
    // Why not just put the file in wwwroot? Everything in wwwroot is a static file: anyone who
    // knows (or guesses, or finds in a browser history) the URL gets it, logged in or not, and no
    // code of ours runs. Here the file has no URL at all; every download goes through this action,
    // which checks the login and the owner on every request.
    [HttpGet]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var file = await _db.PatientFiles
            .Include(f => f.Patient)
            .SingleOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (file == null)
        {
            return NotFound();
        }

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isClinicStaff = User.IsInRole("admin") || User.IsInRole("staff") || User.IsInRole("doctor");
        var isOwnFile = User.IsInRole("patient") && file.Patient.UserId == userId;
        if (!isClinicStaff && !isOwnFile)
        {
            // A real 403 status, with the friendly access-denied page as its body.
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View("~/Views/Account/AccessDenied.cshtml");
        }

        var fullPath = UploadedFiles.PatientFileFullPath(file.FilePath, _env.ContentRootPath);
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        // File(stream, content type, download name): sent with the original file name.
        // The stream is closed by ASP.NET after sending.
        return File(System.IO.File.OpenRead(fullPath), UploadedFiles.PatientFileContentType(file.FilePath), file.OriginalName);
    }

    // POST /PatientFiles/Delete/5
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var file = await _db.PatientFiles.FindAsync([id], cancellationToken);
        if (file == null)
        {
            return NotFound();
        }

        // Database row first, then the file on disk: if the delete failed, the row would still
        // point to an existing file instead of a missing one.
        _db.PatientFiles.Remove(file);
        await _db.SaveChangesAsync(cancellationToken);
        UploadedFiles.DeletePatientFile(file.FilePath, _env.ContentRootPath);

        TempData["Status"] = $"File \"{file.OriginalName}\" deleted.";
        return RedirectToAction("Details", "Patients", new { id = file.PatientId });
    }
}
