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
        var totalCount = await _db.Patients.CountAsync(cancellationToken);

        // At least 1 page, so an empty table still shows "Page 1 of 1".
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PatientListViewModel.PageSize));

        // Out-of-range page numbers (0, -3, 999) are clamped instead of causing an error.
        page = Math.Clamp(page, 1, totalPages);

        // OrderBy is required: without it the database may return rows in any order and pages overlap.
        var patients = await _db.Patients
            .OrderBy(p => p.Id)
            .Skip((page - 1) * PatientListViewModel.PageSize)
            .Take(PatientListViewModel.PageSize)
            .ToListAsync(cancellationToken);

        return View(new PatientListViewModel
        {
            Patients = patients,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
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
        var patient = await _db.Patients.FindAsync([id], cancellationToken);
        if (patient == null)
        {
            return NotFound();
        }

        var input = new PatientInput
        {
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Email = patient.Email,
            Phone = patient.Phone,
            City = patient.City,
            CurrentPhotoPath = patient.PhotoPath
        };
        return View(input);
    }

    // POST /Patients/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, PatientInput input, CancellationToken cancellationToken)
    {
        var patient = await _db.Patients.FindAsync([id], cancellationToken);
        if (patient == null)
        {
            return NotFound();
        }
        // [BindNever] leaves this empty after a POST, and the view needs it if we redisplay the form.
        input.CurrentPhotoPath = patient.PhotoPath;

        if (input.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(PatientInput.DateOfBirth), "Date of birth can't be in the future.");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        string? newPhotoPath = null;
        if (input.Photo != null)
        {
            newPhotoPath = await SavePhotoAsync(input.Photo, cancellationToken);
            if (newPhotoPath == null)
            {
                return View(input); // SavePhotoAsync already added the error message
            }
        }

        patient.FullName = input.FullName.Trim();
        patient.DateOfBirth = input.DateOfBirth!.Value;
        patient.Email = input.Email.Trim().ToLower();
        patient.Phone = input.Phone.Trim();
        patient.City = string.IsNullOrWhiteSpace(input.City) ? null : input.City.Trim();

        string? oldPhotoPath = null;
        if (newPhotoPath != null)
        {
            oldPhotoPath = patient.PhotoPath;
            patient.PhotoPath = newPhotoPath;
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientsEmailUnique))
        {
            DeletePhoto(newPhotoPath); // the save failed, so don't keep the new file (null is ignored)
            ModelState.AddModelError(nameof(PatientInput.Email), "This email is already registered.");
            return View(input);
        }

        // Only after the save succeeded: the database no longer points to the old file.
        DeletePhoto(oldPhotoPath);

        TempData["Status"] = "Patient updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Patients/Delete/5   (form field "page" = the list page to go back to)
    // Deletes the patient and, through ON DELETE CASCADE in schema.sql, their appointments,
    // visits and patient_files rows. Then deletes their uploaded files from disk.
    [HttpPost]
    public async Task<IActionResult> Delete(int id, int page = 1, CancellationToken cancellationToken = default)
    {
        var patient = await _db.Patients.FindAsync([id], cancellationToken);
        if (patient == null)
        {
            return NotFound();
        }

        // Read the file paths BEFORE the delete: afterwards the patient_files rows are gone.
        var photoPath = patient.PhotoPath;
        var filePaths = await _db.PatientFiles
            .Where(f => f.PatientId == id)
            .Select(f => f.FilePath)
            .ToListAsync(cancellationToken);

        // Step 4: also delete this patient's future appointments from Google Calendar here.

        _db.Patients.Remove(patient);
        await _db.SaveChangesAsync(cancellationToken);

        // Only after the database delete succeeded: if it had failed, the patient would keep their files.
        DeletePhoto(photoPath);
        foreach (var filePath in filePaths)
        {
            DeletePatientFile(filePath);
        }

        TempData["Status"] = "Patient deleted, with their appointments, visits and files.";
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

    // Deletes a file of a patient_files row from wwwroot/uploads/patient-files/.
    // Does nothing if the file is already gone.
    private void DeletePatientFile(string filePath)
    {
        // GetFileName keeps us inside the uploads folder whatever the stored path contains.
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", "patient-files", Path.GetFileName(filePath));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
