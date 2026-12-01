namespace ClinicBook.Models;

// Everything the doctor list page needs: the results and the filter values.
public class DoctorListViewModel
{
    public List<Doctor> Doctors { get; set; } = [];
    public List<string> Specialties { get; set; } = [];
    public string? Search { get; set; }
    public string? Specialty { get; set; }
}
