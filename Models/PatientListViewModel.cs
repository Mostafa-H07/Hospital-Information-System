using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Patients/Index.cshtml shows: one page of patients plus paging info.
public class PatientListViewModel
{
    // The choices in the "Patients per page" drop-down. The controller accepts only these;
    // anything else in the URL (pageSize=7, pageSize=abc) falls back to DefaultPageSize.
    public static readonly int[] AllowedPageSizes = [5, 10, 20, 50];
    public const int DefaultPageSize = 10;

    public List<Patient> Patients { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
