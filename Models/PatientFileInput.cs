using System.ComponentModel.DataAnnotations;

namespace HospitalInformationSystem.Models;

// What the "Upload file" form on the patient profile posts (to /PatientFiles/Upload).
public class PatientFileInput
{
    // The four categories (schema.sql has the matching CHECK), with the text shown in the form.
    public static readonly Dictionary<string, string> Categories = new()
    {
        ["xray"] = "X-ray",
        ["report"] = "Report",
        ["referral"] = "Referral",
        ["other"] = "Other",
    };

    public int PatientId { get; set; }

    [Required]
    [Display(Name = "Category")]
    public string Category { get; set; } = "xray";

    [StringLength(255)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "File")]
    public IFormFile? File { get; set; }
}
