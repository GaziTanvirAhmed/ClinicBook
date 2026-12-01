# ClinicBook

A doctor appointment booking web app built with **ASP.NET Core MVC**. Patients find a doctor, pick a free time and request an appointment. The clinic admin manages doctors and visit times, and confirms or cancels requests.

This is a demo project. All doctors, patients and phone numbers are made up.

![Doctor list with search and specialty filter](docs/screenshots/doctors.png)

## Features

**Patients**

- Search doctors by name and filter by specialty
- See visiting hours, fees and free times
- Register, log in and request an appointment
- See their own appointments and cancel upcoming ones

**Admin**

- Add, edit and delete doctors
- Add and delete each doctor's visit times
- See appointments from today onward, then confirm or cancel them
- Doctors and times that have booking history cannot be deleted

| Choose a time | Book it |
|---|---|
| ![Free times on a doctor page](docs/screenshots/doctor-times.png) | ![Booking form](docs/screenshots/booking.png) |

![Admin appointment list](docs/screenshots/admin-appointments.png)

## No double booking

Checking "is this time free?" in code is not enough: two people can pass the check at the same moment. ClinicBook uses two layers:

1. The controller checks the time first and shows a friendly message.
2. The database has a **filtered unique index**, so each time slot can have only one appointment that is not cancelled. If two requests arrive together, the second one fails in the database and the patient is asked to choose another time.

A cancelled time becomes free again. See [`ApplicationDbContext.cs`](Data/ApplicationDbContext.cs) and [`AppointmentsController.cs`](Controllers/AppointmentsController.cs).

## Security

- Login and roles with ASP.NET Core Identity
- Admin pages are protected on the server with `[Authorize(Roles = "Admin")]`
- Anti-forgery tokens are checked on form posts
- Form binding is limited, so a user cannot set fields such as the appointment status
- Patients can see and cancel only their own appointments
- The admin password is not stored in the source code

## Built with

ASP.NET Core MVC (.NET 10), Entity Framework Core, SQLite, ASP.NET Core Identity, Razor views and Bootstrap.

## Run it on your computer

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). Run these commands in the project folder.

**1. Set the admin account** (before the first run). Choose your own password: at least 6 characters with an uppercase letter, a lowercase letter, a number and a symbol.

```bash
dotnet user-secrets set "Admin:Email" "admin@clinicbook.test"
dotnet user-secrets set "Admin:Password" "<your password>"
```

**2. Start the app**

```bash
dotnet run --launch-profile http
```

Open http://localhost:5248.

The SQLite database is created on the first run, with sample doctors and visit times for the next two weeks. To try the patient side, register with a different email address.

User secrets are read only in the Development environment, and they are not encrypted. A real deployment needs a proper secret store.

## Limitations

This is a learning and portfolio project. Before real use it would need:

- Email confirmation and a way to reset passwords by email (no email sender is set up)
- Appointment reminders by SMS or email
- A limit on how many times one account can book
- Time zone handling (times use the server's local time)
- Database migrations (the database is created with `EnsureCreated`, so after a model change the database file must be deleted and created again)
- Automated tests
