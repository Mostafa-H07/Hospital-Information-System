using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HospitalInformationSystem.Models;

// What the doctor profile form (/Doctors/Edit/5) posts. Name and email are part of the account
// and aren't edited here.
public class DoctorEditInput
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Specialty")]
    public string Specialty { get; set; } = "";

    [StringLength(2000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Bio")]
    public string? Bio { get; set; }

    // Optional: a new photo replaces the current one.
    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    // Shown on the form; never read from the posted form, the controller sets them.
    [BindNever, ValidateNever]
    public string FullName { get; set; } = "";

    [BindNever, ValidateNever]
    public string? CurrentPhotoPath { get; set; }
}
