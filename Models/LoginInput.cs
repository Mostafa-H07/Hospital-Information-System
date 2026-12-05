using System.ComponentModel.DataAnnotations;

namespace HospitalInformationSystem.Models;

// What the login form posts.
public class LoginInput
{
    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";
}
