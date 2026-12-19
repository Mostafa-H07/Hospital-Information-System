using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HospitalInformationSystem.Data;

// Saving and deleting the files users upload. Used by PatientsController (register, edit, delete)
// and AccountController (self-registration), so the rules live in one place.
//   Patient photos:  wwwroot/uploads/patients/{Guid}{ext}       -> patients.photo_path
//   Patient files:   wwwroot/uploads/patient-files/{Guid}{ext}  -> patient_files.file_path
// The database stores only the web path (e.g. "/uploads/patients/3f2a....jpg"), never the file.
public static class UploadedFiles
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] AllowedPhotoExtensions = [".jpg", ".jpeg", ".png"];
    private static readonly string[] AllowedPhotoContentTypes = ["image/jpeg", "image/png"];

    // Checks and saves an uploaded photo. Returns the web path to store in PhotoPath.
    // If the file is not acceptable it adds an error on the form's "Photo" field and returns null,
    // so the caller just does: if (photoPath == null) return View(input);
    public static async Task<string?> SavePatientPhotoAsync(IFormFile photo, ModelStateDictionary modelState,
        string webRootPath, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

        // Check both: the extension decides how the file is served, the content type is what the browser sent.
        if (!AllowedPhotoExtensions.Contains(extension) || !AllowedPhotoContentTypes.Contains(photo.ContentType.ToLowerInvariant()))
        {
            modelState.AddModelError("Photo", "The photo must be a .jpg, .jpeg or .png image.");
            return null;
        }
        if (photo.Length == 0)
        {
            modelState.AddModelError("Photo", "The photo file is empty.");
            return null;
        }
        if (photo.Length > MaxPhotoBytes)
        {
            modelState.AddModelError("Photo", "The photo must be 2 MB or smaller.");
            return null;
        }

        // A new random name: never trust the uploaded file name (clashes, odd characters, "../" tricks).
        var fileName = $"{Guid.NewGuid()}{extension}";
        var folder = Path.Combine(webRootPath, "uploads", "patients");
        Directory.CreateDirectory(folder);

        await using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew))
        {
            await photo.CopyToAsync(stream, cancellationToken);
        }

        return $"/uploads/patients/{fileName}";
    }

    // Deletes a photo saved by SavePatientPhotoAsync. Does nothing if the path is null or the file is already gone.
    public static void DeletePatientPhoto(string? photoPath, string webRootPath)
    {
        DeleteFile(photoPath, Path.Combine(webRootPath, "uploads", "patients"));
    }

    // Deletes the file of a patient_files row. Does nothing if the file is already gone.
    public static void DeletePatientFile(string? filePath, string webRootPath)
    {
        DeleteFile(filePath, Path.Combine(webRootPath, "uploads", "patient-files"));
    }

    private static void DeleteFile(string? webPath, string folder)
    {
        if (string.IsNullOrEmpty(webPath))
        {
            return;
        }

        // GetFileName keeps us inside the uploads folder whatever the stored path contains.
        var fullPath = Path.Combine(folder, Path.GetFileName(webPath));
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
