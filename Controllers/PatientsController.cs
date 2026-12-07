using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// [Authorize] on the class protects EVERY action in this controller: anyone who
// isn't logged in is sent to /login (and brought back here afterwards).
// Don't add [AllowAnonymous] to any action here.
[Authorize]
public class PatientsController : Controller
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] AllowedPhotoExtensions = [".jpg", ".jpeg", ".png"];
    private static readonly string[] AllowedPhotoContentTypes = ["image/jpeg", "image/png"];

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public PatientsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // GET /Patients?page=2
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
    {
        // TODO (feature/patient-list):
        //  1. totalCount = await _db.Patients.CountAsync(cancellationToken)
        //  2. totalPages = at least 1: Math.Max(1, (int)Math.Ceiling(totalCount / (double)PatientListViewModel.PageSize))
        //  3. Clamp page into 1..totalPages (page=0, page=-3, page=999 must all work, never error).
        //  4. Load the page: _db.Patients.OrderBy(p => p.Id)
        //        .Skip((page - 1) * PatientListViewModel.PageSize).Take(PatientListViewModel.PageSize)
        //        .ToListAsync(cancellationToken)
        //     (OrderBy is required: without it the database may return rows in any order and pages overlap.)
        //  5. return View(new PatientListViewModel { Patients = ..., Page = page, TotalPages = ..., TotalCount = ... })
        //  Then build Views/Patients/Index.cshtml (see the TODO there).
        await Task.CompletedTask; // placeholder so this builds: delete once the real code awaits something
        return View(new PatientListViewModel());
    }

    // GET /Patients/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PatientInput());
    }

    // POST /Patients/Create
    [HttpPost]
    public async Task<IActionResult> Create(PatientInput input, CancellationToken cancellationToken)
    {
        if (input.Photo == null)
        {
            ModelState.AddModelError(nameof(PatientInput.Photo), "Please choose a photo.");
        }
        if (input.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(PatientInput.DateOfBirth), "Date of birth can't be in the future.");
        }
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var photoPath = await SavePhotoAsync(input.Photo!, cancellationToken);
        if (photoPath == null)
        {
            return View(input);
        }

        var patient = new Patient
        {
            FullName = input.FullName.Trim(),
            DateOfBirth = input.DateOfBirth!.Value,
            Email = input.Email.Trim().ToLower(),
            Phone = input.Phone.Trim(),
            City = string.IsNullOrWhiteSpace(input.City) ? null : input.City.Trim(),
            PhotoPath = photoPath,
        };

        _db.Patients.Add(patient);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientsEmailUnique))
        {
            DeletePhoto(photoPath);
            ModelState.AddModelError(nameof(PatientInput.Email), "This email is already registered.");
            return View(input);
        }
        catch
        {
            DeletePhoto(photoPath);
            throw;
        }

        TempData["Status"] = "Patient registered.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Patients/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        // TODO (feature/patient-edit-delete):
        //  1. var patient = await _db.Patients.FindAsync([id], cancellationToken);
        //     if (patient == null) return NotFound();
        //  2. Copy the fields into a new PatientInput (FullName, DateOfBirth, Email, Phone, City)
        //     and set CurrentPhotoPath = patient.PhotoPath so the view can show it.
        //  3. return View(input);
        await Task.CompletedTask; // placeholder so this builds: delete once the real code awaits something
        return View(new PatientInput());
    }

    // POST /Patients/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, PatientInput input, CancellationToken cancellationToken)
    {
        // TODO (feature/patient-edit-delete):
        //  1. Load the patient by id (404 if missing). Set input.CurrentPhotoPath = patient.PhotoPath
        //     (it's [BindNever], so it is empty after a POST and the view needs it if we redisplay).
        //  2. Same date-of-birth check as Create. A photo is OPTIONAL here.
        //  3. if (!ModelState.IsValid) return View(input);
        //  4. If input.Photo != null: newPhotoPath = await SavePhotoAsync(input.Photo, cancellationToken);
        //     if it returns null, return View(input).
        //  5. Copy input onto the loaded patient (same Trim / lower-case email / empty City -> null as Create).
        //     If there is a new photo: remember oldPhotoPath = patient.PhotoPath, then patient.PhotoPath = newPhotoPath.
        //  6. SaveChangesAsync with the same duplicate-email catch as Create
        //     (in the catch: DeletePhoto(newPhotoPath), add the Email error, return View(input)).
        //  7. Only AFTER the save succeeded: DeletePhoto(oldPhotoPath). (If the save failed, the old file
        //     must still be there, because the database still points to it.)
        //  8. TempData["Status"] = "Patient updated."; return RedirectToAction(nameof(Index));
        await Task.CompletedTask; // placeholder so this builds: delete once the real code awaits something
        return View(input);
    }

    // POST /Patients/Delete/5   (form field "page" = the list page to go back to)
    [HttpPost]
    public async Task<IActionResult> Delete(int id, int page = 1, CancellationToken cancellationToken = default)
    {
        // TODO (feature/patient-edit-delete):
        //  1. var patient = await _db.Patients.FindAsync([id], cancellationToken);
        //     if (patient == null) return NotFound();
        //  2. _db.Patients.Remove(patient); await _db.SaveChangesAsync(cancellationToken);
        //  3. Then delete the file: DeletePhoto(patient.PhotoPath);
        //     (DB first: if the delete fails, the patient still has their photo.)
        //  4. TempData["Status"] = "Patient deleted.";
        //  5. return RedirectToAction(nameof(Index), new { page });
        //     (Index clamps the page, so deleting the last row on the last page still works.)
        await Task.CompletedTask; // placeholder so this builds: delete once the real code awaits something
        TempData["Status"] = "Delete is not implemented yet.";
        return RedirectToAction(nameof(Index), new { page });
    }

    // Checks and saves an uploaded photo to wwwroot/uploads/patients/{Guid}{ext}.
    // Returns the web path to store in Patient.PhotoPath (e.g. "/uploads/patients/3f2a....jpg").
    // If the file is not acceptable it adds an error on the Photo field and returns null,
    // so the caller just does: if (photoPath == null) return View(input);
    private async Task<string?> SavePhotoAsync(IFormFile photo, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

        // Check both: the extension decides how the file is served, the content type is what the browser sent.
        if (!AllowedPhotoExtensions.Contains(extension) || !AllowedPhotoContentTypes.Contains(photo.ContentType.ToLowerInvariant()))
        {
            ModelState.AddModelError(nameof(PatientInput.Photo), "The photo must be a .jpg, .jpeg or .png image.");
            return null;
        }
        if (photo.Length == 0)
        {
            ModelState.AddModelError(nameof(PatientInput.Photo), "The photo file is empty.");
            return null;
        }
        if (photo.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(PatientInput.Photo), "The photo must be 2 MB or smaller.");
            return null;
        }

        // A new random name: never trust the uploaded file name (clashes, odd characters, "../" tricks).
        var fileName = $"{Guid.NewGuid()}{extension}";
        var folder = Path.Combine(_env.WebRootPath, "uploads", "patients");
        Directory.CreateDirectory(folder);

        await using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew))
        {
            await photo.CopyToAsync(stream, cancellationToken);
        }

        return $"/uploads/patients/{fileName}";
    }

    // Deletes a photo saved by SavePhotoAsync. Does nothing if the path is null or the file is already gone.
    private void DeletePhoto(string? photoPath)
    {
        if (string.IsNullOrEmpty(photoPath))
        {
            return;
        }

        // GetFileName keeps us inside the uploads folder whatever the stored path contains.
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", "patients", Path.GetFileName(photoPath));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
