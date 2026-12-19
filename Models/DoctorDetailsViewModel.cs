using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Doctors/Details.cshtml shows.
public class DoctorDetailsViewModel
{
    public Doctor Doctor { get; set; } = null!;

    // Admin, or the doctor looking at their own profile.
    public bool CanEdit { get; set; }

    // Only for admin and staff (null for everyone else): booked appointments from today on.
    public int? UpcomingAppointments { get; set; }
}
