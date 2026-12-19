using System.ComponentModel.DataAnnotations;
using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HospitalInformationSystem.Models;

// What the "Book appointment" form (/Appointments/Create) posts.
public class AppointmentInput
{
    // The three appointment types (schema.sql has the matching CHECK), in workflow order.
    public static readonly string[] Types = ["consultation", "treatment", "follow_up"];

    // Fixed 30-minute slots in clinic hours: 09:00, 09:30, ..., 16:30 (the last slot ends at 17:00).
    public static readonly string[] TimeSlots =
        Enumerable.Range(0, 16).Select(i => new TimeOnly(9, 0).AddMinutes(30 * i).ToString("HH:mm")).ToArray();

    // The patient comes from one of two places (the controller decides):
    //  - PatientSearch: the searchable text box. Its <datalist> suggestions look like
    //    "Fatma Ali Ibrahim (#2, 1992-07-22)", and the server reads the id after "#".
    //  - PatientId: a hidden field, when the form was opened with ?patientId= (from a profile or
    //    a "Book follow-up" link) and the patient is shown as read-only text.
    [Display(Name = "Patient")]
    public int? PatientId { get; set; }

    [StringLength(200)]
    [Display(Name = "Patient")]
    public string? PatientSearch { get; set; }

    // The chosen patient's name, for the read-only display. Filled by the controller.
    [BindNever, ValidateNever]
    public string? PatientName { get; set; }

    [Required(ErrorMessage = "Choose a doctor.")]
    [Display(Name = "Doctor")]
    public int? DoctorId { get; set; }

    [Required(ErrorMessage = "Choose a date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date")]
    public DateOnly? Date { get; set; }

    // "HH:mm", one of TimeSlots (checked in the controller).
    [Required(ErrorMessage = "Choose a time.")]
    [Display(Name = "Time")]
    public string? Time { get; set; }

    [Required]
    [Display(Name = "Type")]
    public string AppointmentType { get; set; } = "consultation";

    [StringLength(1000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Notes (reason for the visit)")]
    public string? Notes { get; set; }

    // For the drop-downs. Never read from the posted form; the controller fills them.
    [BindNever, ValidateNever]
    public List<Patient> Patients { get; set; } = [];

    [BindNever, ValidateNever]
    public List<Doctor> Doctors { get; set; } = [];
}
