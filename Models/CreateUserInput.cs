using System.ComponentModel.DataAnnotations;
using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HospitalInformationSystem.Models;

// What the admin's "Create account" form (/Users/Create) posts.
// Admins create staff and doctor accounts only; patients sign up themselves at /register.
public class CreateUserInput
{
    // The roles this form may create. Checked in the controller, so a hand-made POST
    // with role=admin is refused.
    public static readonly string[] AllowedRoles = ["staff", "doctor"];

    [Required]
    [Display(Name = "Role")]
    public string Role { get; set; } = "staff";

    [Required]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required]
    [EmailAddress]
    [StringLength(254)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "The password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";

    // ---- Doctor accounts only (the controller requires Specialty when Role is "doctor") ----

    [StringLength(100)]
    [Display(Name = "Specialty")]
    public string? Specialty { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [StringLength(20)]
    [RegularExpression(@"^(?=.{7,20}$)\+?[0-9 ]+$",
        ErrorMessage = "Enter 7-20 digits and spaces, optionally starting with +, e.g. +20 10 1234 5678.")]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [StringLength(2000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Short bio")]
    public string? Bio { get; set; }

    // Create a Google Calendar for the new doctor (the checkbox, ticked by default). An unticked
    // checkbox posts nothing, but the checkbox tag helper adds a hidden "false", so it binds to false.
    [Display(Name = "Create Google Calendar for this doctor")]
    public bool CreateCalendar { get; set; } = true;

    // Whether calendar sync is on (decides if the checkbox is shown). Set by the controller, never posted.
    [BindNever]
    [ValidateNever]
    public bool CalendarEnabled { get; set; }

    // For the department drop-down. Never read from the posted form; the controller fills it.
    [BindNever]
    [ValidateNever]
    public List<Department> Departments { get; set; } = [];
}
