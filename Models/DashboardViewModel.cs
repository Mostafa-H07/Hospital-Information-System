namespace HospitalInformationSystem.Models;

// The rows the dashboard's raw SQL queries return (Database.SqlQuery<T>). EF maps each column to
// the property with the same name in snake_case: total_patients -> TotalPatients, label -> Label.
public record HeadlineNumbers(int TotalPatients, int TotalDoctors, int AppointmentsToday, int UpcomingBooked, int UnhandledMessages);
public record LabelCount(string Label, int Total);
public record MonthCount(DateOnly Month, int Total);
public record DoctorStats(string DoctorName, int Total, int Completed, int Cancelled, int Booked);

// What Views/Dashboard/Index.cshtml shows.
public class DashboardViewModel
{
    public HeadlineNumbers Headline { get; set; } = null!;
    public List<LabelCount> ByStatus { get; set; } = [];
    public List<LabelCount> VisitsByMonth { get; set; } = [];       // months turned into labels like "Jul 2026"
    public List<DoctorStats> PerDoctor { get; set; } = [];
    public List<LabelCount> ByType { get; set; } = [];
    public List<LabelCount> TopProcedures { get; set; } = [];
    public List<LabelCount> NewPatientsByMonth { get; set; } = [];
}
