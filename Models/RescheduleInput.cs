using System.ComponentModel.DataAnnotations;
using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HospitalInformationSystem.Models;

// What the reschedule form posts: only the date and time can change.
public class RescheduleInput
{
    [Required(ErrorMessage = "Choose a date.")]
    [DataType(DataType.Date)]
    [Display(Name = "New date")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Choose a time.")]
    [Display(Name = "New time")]
    public string? Time { get; set; }

    // The appointment being moved, shown above the form. Filled by the controller.
    [BindNever, ValidateNever]
    public Appointment Appointment { get; set; } = null!;
}
