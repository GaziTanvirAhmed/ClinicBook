using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ClinicBook.Models;

// The clinic books a time for a walk-in or phone patient. Like BookingViewModel it has only
// the fields the admin may fill in; the status and the account come from the server.
public class AdminBookingViewModel
{
    public int DoctorId { get; set; }
    public int SlotId { get; set; }

    [Display(Name = "Patient name"), Required, StringLength(100)]
    public string PatientName { get; set; } = "";

    [Display(Name = "Mobile number"), Required]
    [RegularExpression(PatientProfile.MobilePattern, ErrorMessage = PatientProfile.MobileError)]
    public string Phone { get; set; } = "";

    // Optional. When the patient has an account, the booking shows up there and emails go to it.
    [Display(Name = "Account email (optional)"), StringLength(100), EmailAddress]
    public string? AccountEmail { get; set; }

    // Only for showing on the page.
    [BindNever, ValidateNever]
    public List<(int Id, string Name)> Doctors { get; set; } = [];

    [BindNever, ValidateNever]
    public List<TimeSlot> Slots { get; set; } = [];
}
