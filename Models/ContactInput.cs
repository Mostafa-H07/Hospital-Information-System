using System.ComponentModel.DataAnnotations;

namespace HospitalInformationSystem.Models;

// What the public contact form (/Contact) posts.
public class ContactInput
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required]
    [EmailAddress]
    [StringLength(254)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    // Optional, same format as the patient phone.
    [StringLength(20)]
    [RegularExpression(@"^(?=.{7,20}$)\+?[0-9 ]+$",
        ErrorMessage = "Enter 7-20 digits and spaces, optionally starting with +, e.g. +20 10 1234 5678.")]
    [Display(Name = "Phone (optional)")]
    public string? Phone { get; set; }

    [Required]
    [StringLength(150)]
    [Display(Name = "Subject")]
    public string Subject { get; set; } = "";

    [Required]
    [StringLength(4000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Message")]
    public string Message { get; set; } = "";
}
