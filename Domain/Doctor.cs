namespace HospitalInformationSystem.Domain;

// Maps to the "doctors" table (see database/schema.sql). In our clinic, the dentists.
public class Doctor
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Specialty { get; set; }

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // The doctor's login account, or null if they don't have one.
    public int? UserId { get; set; }
    public User? User { get; set; }

    public string? Bio { get; set; }

    // Web path of the doctor's photo, like Patient.PhotoPath.
    public string? PhotoPath { get; set; }

    // The doctor's Google Calendar ID (used in step 4).
    public string? CalendarId { get; set; }
}
