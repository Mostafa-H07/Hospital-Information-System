using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Patients/Index.cshtml shows: one page of patients plus paging info.
public class PatientListViewModel
{
    public List<Patient> Patients { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
