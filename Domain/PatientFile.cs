namespace HospitalInformationSystem.Domain;

// Maps to the "patient_files" table (see database/schema.sql): an uploaded document for a patient.
public class PatientFile
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    // The user who uploaded it, or null if that account was removed.
    public int? UploadedBy { get; set; }

    // "xray", "report", "referral" or "other" (schema.sql has a CHECK).
    public string Category { get; set; } = "other";

    // Web path of the stored file (like Patient.PhotoPath); the file itself is on disk.
    public string FilePath { get; set; } = "";

    // The file name as the user uploaded it, shown in the list.
    public string OriginalName { get; set; } = "";

    public string? Description { get; set; }

    // Filled in by the database (DEFAULT now()).
    public DateTime UploadedAt { get; set; }
}
