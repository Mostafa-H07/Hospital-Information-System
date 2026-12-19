using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// [Authorize(Roles = ...)] on the class: only logged-in admin, staff and doctor users can use
// this controller. Anyone not logged in is sent to /login; a logged-in patient gets the
// access-denied page. Actions that change data add a second [Authorize] that allows only
// admin and staff. A user must pass BOTH attributes, so doctors can only view the list.
// Don't add [AllowAnonymous] to any action here.
[Authorize(Roles = "admin,staff,doctor")]
public class PatientsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public PatientsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // GET /Patients?page=2&pageSize=20
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, int pageSize = PatientListViewModel.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        // Only the sizes offered in the drop-down. A value that isn't a number (pageSize=abc)
        // can't be bound to an int, so it also ends up here and falls back to the default.
        if (!PatientListViewModel.AllowedPageSizes.Contains(pageSize))
        {
            pageSize = PatientListViewModel.DefaultPageSize;
        }

        var totalCount = await _db.Patients.CountAsync(cancellationToken);

        // At least 1 page, so an empty table still shows "Page 1 of 1".
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));

        // Out-of-range page numbers (0, -3, 999) are clamped instead of causing an error.
        page = Math.Clamp(page, 1, totalPages);

        // OrderBy is required: without it the database may return rows in any order and pages overlap.
        var patients = await _db.Patients
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return View(new PatientListViewModel
        {
            Patients = patients,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    // GET /Patients/Details/5   (admin, staff, doctor: the patient's profile and history)
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var patient = await _db.Patients.FindAsync([id], cancellationToken);
        if (patient == null)
        {
            return NotFound();
        }

        var model = await PatientProfileViewModel.LoadAsync(_db, patient, cancellationToken);
        model.CanManage = User.IsInRole("admin") || User.IsInRole("staff");
        model.CanUpload = model.CanManage || User.IsInRole("doctor");
        model.Upload.PatientId = patient.Id;
        return View(model);
    }

    // GET /Patients/Create
    [HttpGet]
    [Authorize(Roles = "admin,staff")]
    public IActionResult Create()
    {
        return View(new PatientInput());
    }

    // POST /Patients/Create
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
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

        var photoPath = await UploadedFiles.SavePatientPhotoAsync(input.Photo!, ModelState, _env.WebRootPath, cancellationToken);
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
            UploadedFiles.DeletePatientPhoto(photoPath, _env.WebRootPath);
            ModelState.AddModelError(nameof(PatientInput.Email), "This email is already registered.");
            return View(input);
        }
        catch
        {
            UploadedFiles.DeletePatientPhoto(photoPath, _env.WebRootPath);
            throw;
        }

        TempData["Status"] = "Patient registered.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Patients/Edit/5
    [HttpGet]
    [Authorize(Roles = "admin,staff")]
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
    [Authorize(Roles = "admin,staff")]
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
            newPhotoPath = await UploadedFiles.SavePatientPhotoAsync(input.Photo, ModelState, _env.WebRootPath, cancellationToken);
            if (newPhotoPath == null)
            {
                return View(input); // SavePatientPhotoAsync already added the error message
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
            UploadedFiles.DeletePatientPhoto(newPhotoPath, _env.WebRootPath); // the save failed, so don't keep the new file (null is ignored)
            ModelState.AddModelError(nameof(PatientInput.Email), "This email is already registered.");
            return View(input);
        }

        // Only after the save succeeded: the database no longer points to the old file.
        UploadedFiles.DeletePatientPhoto(oldPhotoPath, _env.WebRootPath);

        TempData["Status"] = "Patient updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Patients/Delete/5   (form fields "page" and "pageSize" = the list page to go back to)
    // Deletes the patient and, through ON DELETE CASCADE in schema.sql, their appointments,
    // visits and patient_files rows. Then deletes their uploaded files from disk.
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Delete(int id, int page = 1, int pageSize = PatientListViewModel.DefaultPageSize,
        CancellationToken cancellationToken = default)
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

        // STEP 4: calendar sync (create / update / delete event)   -> delete the events of this patient's
        // future booked appointments (the CASCADE below removes the rows).

        _db.Patients.Remove(patient);
        await _db.SaveChangesAsync(cancellationToken);

        // Only after the database delete succeeded: if it had failed, the patient would keep their files.
        UploadedFiles.DeletePatientPhoto(photoPath, _env.WebRootPath);
        foreach (var filePath in filePaths)
        {
            UploadedFiles.DeletePatientFile(filePath, _env.ContentRootPath);
        }

        TempData["Status"] = "Patient deleted, with their appointments, visits and files.";
        return RedirectToAction(nameof(Index), new { page, pageSize });
    }
}
