namespace HospitalInformationSystem.Domain;

// Maps to the "visits" table (see database/schema.sql): the clinical record of a completed appointment.
public class Visit
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    // The appointment this visit records, or null (e.g. a walk-in).
    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    // Always UTC (timestamptz).
    public DateTime VisitDate { get; set; }

    // Same values as Appointment.AppointmentType.
    public string Stage { get; set; } = "consultation";

    public string? Procedure { get; set; }   // e.g. "Root canal treatment"
    public string? Teeth { get; set; }       // free text in FDI numbering, e.g. "16, 17"
    public string? Notes { get; set; }
    public string? Outcome { get; set; }

    // Filled in by the database (DEFAULT now()).
    public DateTime CreatedAt { get; set; }
}
