namespace ClinicBook.Models;

// What the home page shows. The numbers come from the database, so they are never made up.
public class HomeViewModel
{
    public int DoctorCount { get; set; }
    public int SpecialtyCount { get; set; }
    public int FreeTimeCount { get; set; }
    public List<string> Specialties { get; set; } = new();
    public List<Doctor> FeaturedDoctors { get; set; } = new();
}
