using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Appointments/Index.cshtml shows: the filters, one page of appointments and paging info.
public class AppointmentListViewModel
{
    public static readonly string[] Statuses = ["booked", "completed", "cancelled"];

    // Filters (null = not filtering on it).
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Doctor { get; set; }   // text matched against the doctor's name
    public string? Status { get; set; }
    public string? Type { get; set; }

    public List<Appointment> Appointments { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

    // Admin and staff can filter by doctor; a doctor only ever sees their own appointments.
    public bool ShowDoctorFilter { get; set; }
    public List<Doctor> Doctors { get; set; } = [];   // the datalist suggestions

    // The query string values for a link to another page with the same filters,
    // used by Previous/Next as asp-all-route-data.
    public Dictionary<string, string> RouteValues(int page)
    {
        var values = new Dictionary<string, string>
        {
            ["page"] = page.ToString(),
            ["pageSize"] = PageSize.ToString(),
        };
        if (From != null) values["from"] = From.Value.ToString("yyyy-MM-dd");
        if (To != null) values["to"] = To.Value.ToString("yyyy-MM-dd");
        if (Doctor != null) values["doctor"] = Doctor;
        if (Status != null) values["status"] = Status;
        if (Type != null) values["type"] = Type;
        return values;
    }
}
