namespace HospitalInformationSystem.Domain;

// Maps to the "appointments" table (see database/schema.sql).
public class Appointment
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    // Date and time of the appointment. Always UTC (timestamptz).
    public DateTime VisitDatetime { get; set; }

    // "consultation", "treatment" or "follow_up" (schema.sql has a CHECK).
    public string AppointmentType { get; set; } = "consultation";

    // "booked", "completed" or "cancelled" (schema.sql has a CHECK).
    public string Status { get; set; } = "booked";

    public string? Notes { get; set; }

    // The matching Google Calendar event (used in step 4).
    public string? GoogleEventId { get; set; }

    // Filled in by the database (DEFAULT now()).
    public DateTime CreatedAt { get; set; }
}
