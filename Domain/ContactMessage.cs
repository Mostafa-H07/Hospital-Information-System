namespace HospitalInformationSystem.Domain;

// Maps to the "contact_messages" table (see database/schema.sql).
public class ContactMessage
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";

    // Filled in by the database (DEFAULT now()).
    public DateTime CreatedAt { get; set; }

    public bool IsHandled { get; set; }
}
