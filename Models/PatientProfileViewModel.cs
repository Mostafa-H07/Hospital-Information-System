using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Models;

// Everything the patient profile shows. Used by /Patients/Details/5 (staff, doctors) and by
// /MyProfile (the patient themself), which share the _PatientProfile partial view.
public class PatientProfileViewModel
{
    public Patient Patient { get; set; } = null!;

    // Booked appointments from now on, soonest first.
    public List<Appointment> Upcoming { get; set; } = [];

    // Visits, past/cancelled appointments and files, merged and sorted newest first.
    public List<TimelineItem> Timeline { get; set; } = [];

    public List<PatientFile> Files { get; set; } = [];

    // What the current user may do on the page (the controllers check again).
    public bool CanManage { get; set; }   // admin, staff: edit, book, reschedule, cancel, delete files
    public bool CanUpload { get; set; }   // admin, staff, doctor: upload files

    // The upload form's fields (asp-for="Upload.Category" posts as Upload.Category).
    public PatientFileInput Upload { get; set; } = new();

    // Loads the profile of one patient. The queries live here once, so both pages show the same.
    public static async Task<PatientProfileViewModel> LoadAsync(AppDbContext db, Patient patient, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var upcoming = await db.Appointments
            .Include(a => a.Doctor)
            .Where(a => a.PatientId == patient.Id && a.Status == "booked" && a.VisitDatetime >= now)
            .OrderBy(a => a.VisitDatetime)
            .ToListAsync(cancellationToken);

        // The timeline comes from three simple queries...
        var visits = await db.Visits
            .Include(v => v.Doctor)
            .Where(v => v.PatientId == patient.Id)
            .ToListAsync(cancellationToken);

        // Completed appointments are already in the timeline as their visit, so here only the
        // cancelled ones and the booked ones whose time has passed (not completed yet).
        var pastAppointments = await db.Appointments
            .Include(a => a.Doctor)
            .Where(a => a.PatientId == patient.Id
                     && (a.Status == "cancelled" || (a.Status == "booked" && a.VisitDatetime < now)))
            .ToListAsync(cancellationToken);

        var files = await db.PatientFiles
            .Where(f => f.PatientId == patient.Id)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync(cancellationToken);

        // ...turned into TimelineItems and merged into one list, sorted in C#, newest first.
        var timeline = new List<TimelineItem>();
        foreach (var v in visits)
        {
            var details = new List<string>();
            if (v.Teeth != null) details.Add($"Teeth {v.Teeth}");
            if (v.Outcome != null) details.Add(v.Outcome);
            details.Add(v.Doctor.FullName);
            timeline.Add(new TimelineItem
            {
                Date = v.VisitDate,
                Kind = "Visit",
                Title = $"{Label(v.Stage)}: {v.Procedure ?? "visit"}",
                Details = string.Join(" · ", details),
            });
        }
        foreach (var a in pastAppointments)
        {
            timeline.Add(new TimelineItem
            {
                Date = a.VisitDatetime,
                Kind = "Appointment",
                Title = a.Status == "cancelled"
                    ? $"Cancelled {a.AppointmentType.Replace('_', '-')} with {a.Doctor.FullName}"
                    : $"{Label(a.AppointmentType)} with {a.Doctor.FullName} (not completed yet)",
                Details = a.Notes,
            });
        }
        foreach (var f in files)
        {
            timeline.Add(new TimelineItem
            {
                Date = f.UploadedAt,
                Kind = "File",
                Title = $"File uploaded: {f.OriginalName}",
                Details = f.Description == null ? f.Category : $"{f.Category} · {f.Description}",
                FileId = f.Id,
            });
        }

        return new PatientProfileViewModel
        {
            Patient = patient,
            Upcoming = upcoming,
            Timeline = timeline.OrderByDescending(t => t.Date).ToList(),
            Files = files,
        };
    }

    // "follow_up" -> "Follow-up", "consultation" -> "Consultation".
    public static string Label(string type)
    {
        var text = type.Replace('_', '-');
        return char.ToUpper(text[0]) + text[1..];
    }
}
