namespace HospitalInformationSystem.Domain;

// Maps to the "patients" table (see database/schema.sql).
// Never bind a form to this class directly: use Models/PatientInput.
public class Patient
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";

    // Stored instead of age, because age goes out of date.
    public DateOnly DateOfBirth { get; set; }

    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? City { get; set; }

    // Web path such as "/uploads/patients/3f2a....jpg", or null when there is no photo.
    // The file itself lives in wwwroot/uploads/patients/.
    public string? PhotoPath { get; set; }

    // The patient's own login account, or null if they never signed up.
    public int? UserId { get; set; }
    public User? User { get; set; }

    // Filled in by the database (DEFAULT now()). Always UTC.
    public DateTime CreatedAt { get; set; }

    // Everything that belongs to the patient. The database deletes these with the patient (CASCADE).
    public List<Appointment> Appointments { get; set; } = [];
    public List<Visit> Visits { get; set; } = [];
    public List<PatientFile> Files { get; set; } = [];
}
