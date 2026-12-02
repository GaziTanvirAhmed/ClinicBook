using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ClinicBook.Models;

// What the booking form sends. It has only the fields a patient may fill in,
// so nobody can post their own Status or UserId.
public class BookingViewModel
{
    public int SlotId { get; set; }

    [Display(Name = "Patient name"), Required, StringLength(100)]
    public string PatientName { get; set; } = "";

    [Display(Name = "Mobile number"), Required]
    [RegularExpression(PatientProfile.MobilePattern, ErrorMessage = PatientProfile.MobileError)]
    public string Phone { get; set; } = "";

    // Only for showing on the page. The server fills it; the form cannot.
    [BindNever, ValidateNever]
    public TimeSlot? Slot { get; set; }
}
