using System.ComponentModel.DataAnnotations;

namespace HospitalInformationSystem.Models;

// What the public /register form posts. Patients only: the account always gets role "patient".
// The patient fields use the same rules as PatientInput.
public class RegisterInput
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

    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "The password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    // [Compare] adds an error when this doesn't match Password.
    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";

    // Optional here (staff's Register patient form requires one).
    [Display(Name = "Photo (optional)")]
    public IFormFile? Photo { get; set; }
}
