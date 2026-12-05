using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HospitalInformationSystem.Models;

// The ONE form model for both Create and Edit of a patient.
// The form binds to this class, never to Domain.Patient, so a user can't post
// fields we don't want them to set (Id, CreatedAt, PhotoPath).
public class PatientInput
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    // Nullable so [Required] can tell "left empty" apart from a real date.
    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(254)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    // Optional leading +, then digits and spaces, 7-20 characters in total.
    [Required]
    [StringLength(20)]
    [RegularExpression(@"^(?=.{7,20}$)\+?[0-9 ]+$",
        ErrorMessage = "Enter 7-20 digits and spaces, optionally starting with +, e.g. +20 10 1234 5678.")]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = "";

    [StringLength(100)]
    [Display(Name = "City")]
    public string? City { get; set; }

    // Required on Create (checked in the controller), optional on Edit.
    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    // Edit only: the photo currently saved, so the form can show it.
    // [BindNever] means it's never read from the posted form; the controller sets it.
    [BindNever]
    public string? CurrentPhotoPath { get; set; }
}
