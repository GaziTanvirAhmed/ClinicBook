# ClinicBook

A doctor appointment booking web app built with **ASP.NET Core MVC**. Patients find a doctor, pick a free time and request an appointment. The clinic admin manages doctors and visit times, and confirms or cancels requests.

This is a demo project. All doctors, patients and phone numbers are made up.

![Doctor list with search and specialty filter](docs/screenshots/doctors.png)

## Features

**Patients**

- Search doctors by name and filter by specialty
- See visiting hours, fees and free times
- Register with full name and mobile number, log in and request an appointment
- A patient profile: date of birth, gender, blood group, address, emergency contact, allergies and medical notes, with a "profile complete" meter. The booking form is filled in from it
- Change email and password, download a JSON copy of their data, or delete their account
- Get emails: request received, confirmed, cancelled, and a reminder the day before
- Reset a forgotten password by email
- See their own appointments (coming up and history) and cancel upcoming ones

**Admin**

- Settings: clinic name, tagline, phone, address, opening hours, logo and brand colour. They change the whole site and the emails, so the same app can serve any clinic
- Dashboard: today's appointments, requests waiting for confirmation, busiest doctors and the next 7 days
- Add, edit and delete doctors
- Add and delete each doctor's visit times, or make many at once from a weekly schedule (for example Sat and Mon, 5 PM to 9 PM, 20 minutes each)
- See appointments from today onward, then confirm or cancel them
- Search and filter appointments (name, mobile, doctor, email, status, dates), page through them and download them as a CSV file
- Patients: every account that booked, with upcoming, visited and cancelled counts, the full appointment history and the patient's profile (age, blood group, allergies, emergency contact). Search works on name, email and mobile
- Book a time for patients who phone or walk in (confirmed at once)
- Move an appointment to another free time (patients can do the same for their own upcoming ones); both sides get an email
- Doctor days off: no times can be booked on those days
- Doctors and times that have booking history cannot be deleted
- Give a doctor a login (Manage doctors, Edit): set or reset the password, or remove the login

**Doctor** (own login, own portal)

- Lands on "My schedule": today, requests waiting, the next 7 days, free times and the next day off
- Sees only their own appointments, with the patient's profile and history with that doctor
- Confirms or cancels their own appointments (the patient gets an email)
- Manages their own visit times and days off; other doctors' data and the admin screens are not reachable
- Writes a prescription for a confirmed visit (from the day of the visit): complaints, diagnosis, up to 15 medicines (dose, how often, how long, instructions), advice and a follow-up date. It can be changed later

**Prescriptions**

- The patient reads and prints their own prescriptions from "My appointments"; the doctor and the admin can read and print them too. Nobody else can open one (it answers "not found")
- The printed sheet shows the clinic name, doctor, patient, medicines and a signature line; menus are hidden when printing
- Prescriptions for walk-in patients without an account are kept and shown to the doctor and admin only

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
- Patients can see and cancel only their own appointments, and edit only their own profile
- Medical details are shown only to the patient and to the admin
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

The SQLite database (`clinicbook.db`) is created on the first run by the database migrations, with sample doctors and visit times for the next two weeks. To try the patient side, register with a different email address.

User secrets are read only in the Development environment, and they are not encrypted. A real deployment needs a proper secret store.

## Changing the database

The database is created and updated by EF Core migrations, which run when the app starts. An update adds only what is missing, so **existing data is kept**.

After you change a model (for example, add a property to `Doctor`):

```bash
dotnet tool restore
dotnet ef migrations add AddDoctorPhone
```

Then start the app. The new migration is applied to the database. Commit the new files in `Migrations/` together with the model change.

A database file made by a very early version, before migrations existed, is refused with a clear message. Delete it once and the app creates a new one.

## Email

ClinicBook sends email for booking updates, reminders, password reset and (optionally) account confirmation.

- **Without a mail server** (the default), no email is sent. Each one is saved as an `.eml` file in `App_Data/emails`, so you can open it and see what would be sent. This is how to try it on your computer.
- **With a mail server**, set the `Email` section with user secrets or environment variables, for example:

```bash
dotnet user-secrets set "Email:Host" "smtp.example.com"
dotnet user-secrets set "Email:User" "<smtp user>"
dotnet user-secrets set "Email:Password" "<smtp password>"
dotnet user-secrets set "Email:FromAddress" "clinic@example.com"
```

- `Email:RequireConfirmedAccount` = `true` makes new accounts confirm their email before they can log in. Turn it on only when real sending works.
- Reminders are sent by a background service for confirmed appointments in the next 24 hours. `Reminders:HoursBefore` and `Reminders:CheckEverySeconds` change that.
- If the mail server is down, booking still works. The error is written to the log.

## Bangla and English

The whole site, including the admin screens and the emails, works in Bangla and English. A visitor switches with the button in the menu. The choice is kept in a cookie for a year.

- English is the default. To make Bangla the default, set `Localization:DefaultLanguage` to `bn`. The browser's own language list is ignored on purpose.
- Dates, times and numbers follow the language (for example `শনিবার, ৫ ডিসেম্বর ২০২৬, বিকাল ৫:০০`).
- An email is written in the language the patient used when booking, even when the admin confirms from an English screen.
- All Bangla words are in `Localization/BanglaText.cs` (patient screens) and `Localization/BanglaText.Admin.cs` (admin screens). The English text is the key. A text that is missing there simply shows in English.
- Names the clinic types in (doctor names, specialties, clinic details) are shown as typed. The demo doctors are translated.
- The page uses fonts already on the device (Nirmala UI, Noto Sans Bengali and so on). No font file is bundled.
- The CSV download keeps English column names, so it opens the same way in any spreadsheet.

## Limitations

This is a learning and portfolio project. Before real use it would need:

- SMS reminders (email reminders exist)
- A limit on how many times one account can book
- Emails the Identity library sends itself (changing the email address, sending the confirmation again) are English only
- Time zone handling (times use the server's local time)
- Automated tests
