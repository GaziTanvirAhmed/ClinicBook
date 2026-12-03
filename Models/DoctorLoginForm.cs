using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

// The admin creates the login of a doctor. Only these fields can be posted.
public class DoctorLoginForm
{
    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Display(Name = "Password"), Required, DataType(DataType.Password), StringLength(100)]
    public string Password { get; set; } = "";

    [Display(Name = "Confirm password"), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class DoctorPasswordForm
{
    [Display(Name = "New password"), Required, DataType(DataType.Password), StringLength(100)]
    public string Password { get; set; } = "";

    [Display(Name = "Confirm password"), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    public string ConfirmPassword { get; set; } = "";
}
