using HospitalInformationSystem.Domain;

namespace HospitalInformationSystem.Models;

// What Views/Messages/Index.cshtml shows: one page of contact messages plus the filter.
public class MessageListViewModel
{
    // The filter values: "unhandled" (the default), "handled" or "all".
    public static readonly string[] ShowOptions = ["unhandled", "handled", "all"];

    public string Show { get; set; } = "unhandled";
    public List<ContactMessage> Messages { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = Paging.DefaultPageSize;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
