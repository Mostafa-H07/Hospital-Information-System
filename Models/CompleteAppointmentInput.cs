using System.ComponentModel.DataAnnotations;
using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HospitalInformationSystem.Models;

// What the "Complete appointment" form posts: the visit record. The stage is the appointment's type.
public class CompleteAppointmentInput
{
    [Required]
    [StringLength(150)]
    [Display(Name = "Procedure")]
    public string Procedure { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Teeth (e.g. 16, 17)")]
    public string? Teeth { get; set; }

    [StringLength(4000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Clinical notes")]
    public string? Notes { get; set; }

    [StringLength(4000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Outcome")]
    public string? Outcome { get; set; }

    // The appointment being completed, shown above the form. Filled by the controller.
    [BindNever, ValidateNever]
    public Appointment Appointment { get; set; } = null!;
}
