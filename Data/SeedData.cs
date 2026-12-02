using ClinicBook.Models;

namespace ClinicBook.Data;

// Made-up doctors, so the pages have something to show.
public static class SeedData
{
    public static void Ensure(ApplicationDbContext db)
    {
        EnsureSettings(db);
        EnsureDoctors(db);
        EnsureTimeSlots(db);
    }

    // The clinic's own details start with neutral values. The admin changes them on the Settings page.
    private static void EnsureSettings(ApplicationDbContext db)
    {
        if (db.ClinicSettings.Any()) return;

        db.ClinicSettings.Add(new ClinicSettings());
        db.SaveChanges();
    }

    private static void EnsureDoctors(ApplicationDbContext db)
    {
        if (db.Doctors.Any()) return;

        db.Doctors.AddRange(
            new Doctor { Name = "Dr. Nusrat Karim", Specialty = "Medicine", Fee = 700, VisitingHours = "Sat to Wed, 5 PM - 9 PM", About = "General medicine for adults: fever, blood pressure, diabetes and other common problems." },
            new Doctor { Name = "Dr. Arif Hossain", Specialty = "Cardiology", Fee = 1200, VisitingHours = "Sun, Tue, Thu, 6 PM - 9 PM", About = "Heart check-ups, chest pain and follow-up care for heart patients." },
            new Doctor { Name = "Dr. Farhana Rahman", Specialty = "Gynaecology", Fee = 1000, VisitingHours = "Sat, Mon, Wed, 4 PM - 8 PM", About = "Women's health and care during pregnancy." },
            new Doctor { Name = "Dr. Rezaul Alam", Specialty = "Paediatrics", Fee = 800, VisitingHours = "Sat to Thu, 10 AM - 1 PM", About = "Health, growth and vaccination advice for children." },
            new Doctor { Name = "Dr. Sadia Islam", Specialty = "Dermatology", Fee = 900, VisitingHours = "Mon and Thu, 5 PM - 8 PM", About = "Skin, hair and nail problems." },
            new Doctor { Name = "Dr. Mahmud Hasan", Specialty = "Medicine", Fee = 600, VisitingHours = "Sat to Thu, 8 PM - 10 PM", About = "Everyday illness and long-term medicine follow-up." });

        db.SaveChanges();
    }

    // The first three half-hour visits of each visiting day, for the next two weeks.
    private static void EnsureTimeSlots(ApplicationDbContext db)
    {
        if (db.TimeSlots.Any()) return;

        const DayOfWeek sat = DayOfWeek.Saturday, sun = DayOfWeek.Sunday, mon = DayOfWeek.Monday,
            tue = DayOfWeek.Tuesday, wed = DayOfWeek.Wednesday, thu = DayOfWeek.Thursday;

        var schedule = new Dictionary<string, (DayOfWeek[] Days, int Hour)>
        {
            ["Dr. Nusrat Karim"] = ([sat, sun, mon, tue, wed], 17),
            ["Dr. Arif Hossain"] = ([sun, tue, thu], 18),
            ["Dr. Farhana Rahman"] = ([sat, mon, wed], 16),
            ["Dr. Rezaul Alam"] = ([sat, sun, mon, tue, wed, thu], 10),
            ["Dr. Sadia Islam"] = ([mon, thu], 17),
            ["Dr. Mahmud Hasan"] = ([sat, sun, mon, tue, wed, thu], 20),
        };

        foreach (var doctor in db.Doctors.ToList())
        {
            if (!schedule.TryGetValue(doctor.Name, out var visit)) continue;

            for (var offset = 1; offset <= 14; offset++)
            {
                var day = DateTime.Today.AddDays(offset);
                if (!visit.Days.Contains(day.DayOfWeek)) continue;

                for (var i = 0; i < 3; i++)
                {
                    db.TimeSlots.Add(new TimeSlot { DoctorId = doctor.Id, StartsAt = day.AddHours(visit.Hour).AddMinutes(30 * i) });
                }
            }
        }

        db.SaveChanges();
    }
}
