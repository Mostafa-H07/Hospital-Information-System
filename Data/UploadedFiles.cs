using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HospitalInformationSystem.Data;

// Saving and deleting the files users upload, so the rules live in one place.
//   Patient photos: wwwroot/uploads/patients/{Guid}{ext}
//     Public (inside wwwroot): served as static files. patients.photo_path holds the web path,
//     e.g. "/uploads/patients/3f2a....jpg".
//   Patient files (x-rays, reports, referrals): App_Data/patient-files/{Guid}{ext}
//     PRIVATE (outside wwwroot): there is no URL for them. They can only be downloaded through
//     PatientFilesController.Download, which checks who is asking. patient_files.file_path holds
//     only the stored name, e.g. "3f2a....pdf".
// The database never holds the file itself, only where it is.
public static class UploadedFiles
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024;         // 2 MB
    private const long MaxPatientFileBytes = 10 * 1024 * 1024;  // 10 MB

    // Allowed extensions, each with the content type we expect and serve.
    private static readonly Dictionary<string, string> PhotoTypes = new()
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
    };
    private static readonly Dictionary<string, string> PatientFileTypes = new()
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
    };

    // ---- Patient photos (public) --------------------------------------------------------------

    // Checks and saves an uploaded photo. Returns the web path to store in PhotoPath.
    // If the file is not acceptable it adds an error on the form's "Photo" field and returns null,
    // so the caller just does: if (photoPath == null) return View(input);
    public static async Task<string?> SavePatientPhotoAsync(IFormFile photo, ModelStateDictionary modelState,
        string webRootPath, CancellationToken cancellationToken)
    {
        if (!IsAcceptable(photo, PhotoTypes, MaxPhotoBytes, modelState, "Photo",
                "The photo must be a .jpg, .jpeg or .png image.", "The photo must be 2 MB or smaller."))
        {
            return null;
        }

        var fileName = await SaveAsync(photo, PhotosFolder(webRootPath), cancellationToken);
        return $"/uploads/patients/{fileName}";
    }

    // Deletes a photo saved by SavePatientPhotoAsync. Does nothing if the path is null or the file is already gone.
    public static void DeletePatientPhoto(string? photoPath, string webRootPath)
    {
        DeleteFile(photoPath, PhotosFolder(webRootPath));
    }

    public static string PhotosFolder(string webRootPath)
    {
        return Path.Combine(webRootPath, "uploads", "patients");
    }

    // ---- Patient files (private) --------------------------------------------------------------

    // Checks and saves an uploaded patient file. Returns the stored file name for
    // patient_files.file_path, or null (after adding an error on fieldName) if it isn't acceptable.
    public static async Task<string?> SavePatientFileAsync(IFormFile file, ModelStateDictionary modelState,
        string fieldName, string contentRootPath, CancellationToken cancellationToken)
    {
        if (!IsAcceptable(file, PatientFileTypes, MaxPatientFileBytes, modelState, fieldName,
                "The file must be a .pdf, .jpg, .jpeg or .png file.", "The file must be 10 MB or smaller."))
        {
            return null;
        }

        return await SaveAsync(file, PatientFilesFolder(contentRootPath), cancellationToken);
    }

    // The full path on disk of a stored patient file.
    public static string PatientFileFullPath(string filePath, string contentRootPath)
    {
        // GetFileName keeps us inside the folder whatever the stored value contains.
        return Path.Combine(PatientFilesFolder(contentRootPath), Path.GetFileName(filePath));
    }

    // The content type to send with a stored patient file, from its extension.
    public static string PatientFileContentType(string filePath)
    {
        return PatientFileTypes.GetValueOrDefault(Path.GetExtension(filePath).ToLowerInvariant(), "application/octet-stream");
    }

    // Deletes the file of a patient_files row. Does nothing if the file is already gone.
    public static void DeletePatientFile(string? filePath, string contentRootPath)
    {
        DeleteFile(filePath, PatientFilesFolder(contentRootPath));
    }

    public static string PatientFilesFolder(string contentRootPath)
    {
        return Path.Combine(contentRootPath, "App_Data", "patient-files");
    }

    // ---- Shared by both ------------------------------------------------------------------------

    // Checks the extension, the content type and the size. Adds an error on fieldName if one fails.
    private static bool IsAcceptable(IFormFile file, Dictionary<string, string> allowedTypes, long maxBytes,
        ModelStateDictionary modelState, string fieldName, string typeError, string sizeError)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        // Check both: the extension decides how the file is served, the content type is what the browser sent.
        if (!allowedTypes.ContainsKey(extension) || !allowedTypes.ContainsValue(file.ContentType.ToLowerInvariant()))
        {
            modelState.AddModelError(fieldName, typeError);
            return false;
        }
        if (file.Length == 0)
        {
            modelState.AddModelError(fieldName, "The file is empty.");
            return false;
        }
        if (file.Length > maxBytes)
        {
            modelState.AddModelError(fieldName, sizeError);
            return false;
        }
        return true;
    }

    // Saves the upload under a new random name and returns that name.
    private static async Task<string> SaveAsync(IFormFile file, string folder, CancellationToken cancellationToken)
    {
        // A new random name: never trust the uploaded file name (clashes, odd characters, "../" tricks).
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        Directory.CreateDirectory(folder);

        await using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }
        return fileName;
    }

    private static void DeleteFile(string? storedPath, string folder)
    {
        if (string.IsNullOrEmpty(storedPath))
        {
            return;
        }

        // GetFileName keeps us inside the folder whatever the stored path contains.
        var fullPath = Path.Combine(folder, Path.GetFileName(storedPath));
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
