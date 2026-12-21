using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Doctors/Details.cshtml shows.
public class DoctorDetailsViewModel
{
    public Doctor Doctor { get; set; } = null!;

    // Admin, or the doctor looking at their own profile.
    public bool CanEdit { get; set; }

    // Admin, staff and the doctor themself see whether the doctor's Google Calendar is set up.
    public bool ShowCalendarStatus { get; set; }

    // Admin only, when sync is on and the doctor has no calendar yet: the "Create Google Calendar" button.
    public bool CanCreateCalendar { get; set; }

    // Only for admin and staff (null for everyone else): booked appointments from today on.
    public int? UpcomingAppointments { get; set; }
}
