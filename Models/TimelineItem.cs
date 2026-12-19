namespace HospitalInformationSystem.Models;

// One line of a patient's history timeline: a visit, a past/cancelled appointment or an uploaded file.
public class TimelineItem
{
    public DateTime Date { get; set; }          // UTC, like the database
    public string Kind { get; set; } = "";      // "Visit", "Appointment" or "File"
    public string Title { get; set; } = "";
    public string? Details { get; set; }

    // Optional link: the patient file to download (files only).
    public int? FileId { get; set; }
}
