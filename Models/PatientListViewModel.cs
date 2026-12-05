using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Patients/Index.cshtml shows: one page of patients plus paging info.
public class PatientListViewModel
{
    public const int PageSize = 10;

    public List<Patient> Patients { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
