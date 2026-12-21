# Hospital Information System

A Database Systems course project by a team of 4 students. It's a small hospital information system
for a **dental clinic**, built with ASP.NET Core MVC and PostgreSQL.

**Phase 1** covers staff login and patient management (register, list, edit, delete).
**Phase 2** (in progress) adds roles (admin, staff, doctor, patient), patient self-registration,
admin account management, appointments with the dental workflow (consultation → treatment →
follow-up), visit records, patient profiles with a history timeline, private patient files, a public
home page with a contact form, public doctor profiles, a messages inbox, an admin dashboard, and a
one-way sync of appointments to each doctor's Google Calendar. All pages work on phones (the navigation
folds into a "Menu" button).

The team rules are in `CONVENTIONS.md`. It's kept locally (git-ignored), not in the repo.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) (any recent version) and pgAdmin, which installs with it

## Setup

### 1. Set your connection string

Copy `appsettings.Development.example.json` to `appsettings.Development.json` and replace
`YOUR_PASSWORD` with your PostgreSQL password.

```powershell
copy appsettings.Development.example.json appsettings.Development.json
```

`appsettings.Development.json` is git-ignored, so each of us keeps our own password and we never get merge
conflicts over it.

The example file also has a `GoogleCalendar` section. **Set `"Enabled": false` there** unless you have
the Google key (see [Google Calendar sync](#google-calendar-sync)); everything else works without it.

### 2. Run

```bash
dotnet run
```

Open the URL it prints (http://localhost:5133). You see the clinic's public home page; log in with one of
the accounts below.

If the console shows *"Could not connect to the database…"*, check the password in
`appsettings.Development.json` and that PostgreSQL is running. The app stops (exit code 1) instead of
starting without a working database.

## How the database is set up

The SQL scripts in `database/` are the single source of truth for the database. On every start,
`Data/DatabaseInitializer.cs` checks and, only if something is missing:

1. creates the `hospital_db` database,
2. runs `database/schema.sql`, then `database/seed.sql` (in one transaction) if the tables don't exist,
3. creates the login accounts (see below) if the `users` table is empty.

When the tables already exist, the scripts are **not** run again, so your data survives restarts.

### Starting fresh (reset)

Run this **from a terminal** in the repo folder:

```bash
dotnet run -- --reset-db
```

> **The IDE's Run button (Visual Studio, Rider, VS Code) doesn't pass this argument**, so it starts the
> app normally and your old data stays. Always run the reset from a terminal.

This **deletes all data**: it re-runs `schema.sql` and `seed.sql` and deletes the uploaded files in
`wwwroot/uploads/patients/` and `wwwroot/uploads/doctors/` (photos) and `App_Data/patient-files/` (patient files). Use it after a schema change, or to get
the sample data back. (`dotnet run --reset-db`, without the `--`, also works if your SDK passes it on.)

A successful reset prints one line with the row counts:

```
Database reset from schema.sql and seed.sql: 50 patients, 4 doctors, 125 appointments, 92 visits, 5 contact messages.
```

**If a script has an error, the app stops** (exit code 1) with a message naming the file, the line and
PostgreSQL's error, for example:

```
DATABASE SETUP FAILED in database/seed.sql at line 67 (statement starting at line 66): syntax error at or near "oops".
Nothing was changed: the database still has its previous tables and data.
```

Both scripts run in one transaction, so a failed reset changes nothing. Fix the script and run the reset
again. If you don't see the count line, the reset didn't happen.

### Running the scripts by hand

You can still run the scripts yourself (stop the app first, and start it again afterwards so the
login accounts are recreated and linked):

- **pgAdmin:** select `hospital_db`, open *Tools* → *Query Tool*, open the file (folder icon), and run it (F5).
  Do this for `schema.sql` first, then for `seed.sql`.
- **psql** (from the repo folder):

  ```bash
  psql -U postgres -d hospital_db -f database/schema.sql
  psql -U postgres -d hospital_db -f database/seed.sql
  ```

## Pages and who can use them

**Public pages** (no login needed):

| Page | What it shows |
|---|---|
| `/` | The clinic's home page: services, opening hours, the dentists, contact details. Logged-in users get a button to their start page. |
| `/Doctors`, `/Doctors/Details/5` | The dentists and each dentist's profile (photo, specialty, bio). |
| `/Contact` | A contact form (name, email, phone, subject, message). It saves the message and shows a thank-you page. |
| `/login`, `/register` (patients sign up), `/access-denied` | |

**Pages that need a login:**

| Page | admin | staff | doctor | patient |
|---|:-:|:-:|:-:|:-:|
| `/Patients`: patient list (type any number per page, 1–100) | yes | yes | yes | - |
| `/Patients/Create`, `/Patients/Edit/5`, delete a patient | yes | yes | - | - |
| `/Patients/Details/5`: profile, upcoming appointments, history, files | yes | yes | yes | - |
| `/Appointments`: list with filters (date, doctor name, status, type), any number per page | all | all | own only | - |
| `/Appointments/Create`: book; the patient is picked by typing a name (prefilled from a profile or a "Book follow-up" link) | yes | yes | - | - |
| `/Appointments/Reschedule/5`, cancel an appointment | yes | yes | - | - |
| `/Appointments/Complete/5`: record the visit | yes | yes | own only | - |
| Upload a patient file (on the profile) | yes | yes | yes | - |
| Download a patient file | yes | yes | yes | own only |
| Delete a patient file | yes | yes | - | - |
| `/MyProfile`: own details, appointments, history, files (read-only) | - | - | - | yes |
| `/Users`: list users, create staff/doctor accounts | yes | - | - | - |
| `/Messages`: contact-form inbox, mark a message handled (unhandled count in the navigation) | yes | yes | - | - |
| `/Doctors/Edit/5`: edit a dentist's specialty, bio and photo | any | - | own only | - |
| `/Doctors/MyProfile`: shortcut to the logged-in doctor's own profile ("My profile" link) | - | - | yes | - |
| `/Dashboard`: clinic statistics and bar charts | yes | - | - | - |

After login: admin and staff land on `/Patients`, doctors on `/Appointments` (their own, from today),
patients on `/MyProfile`.

**Appointment rules.** Fixed 30-minute slots from 09:00 to 16:30, only in the future. The database
refuses a second booked appointment for the same doctor or the same patient in a slot (partial unique
indexes in `schema.sql`), and the app shows a friendly message. Cancelling keeps the row (status
`cancelled`) and frees the slot. Completing is allowed from the appointment's start time and records the
visit (procedure, teeth, notes, outcome) together with the status change.

**Dashboard.** Every number on `/Dashboard` comes from a hand-written SQL query in
`DashboardController` (run with `Database.SqlQuery`): totals, appointments by status and type,
completed visits and new patients per month for the last six months (months with nothing show 0),
appointments per doctor, and the most common procedures. The bars are plain CSS.

**Patient files are private.** They are stored in `App_Data/patient-files/` (outside `wwwroot`, so
they have no URL) and can only be downloaded through `/PatientFiles/Download/5`, which checks the user.

## Google Calendar sync

Each doctor's appointments are mirrored in a Google Calendar: **booking** creates an event, **rescheduling**
moves it, **cancelling** deletes it, and deleting a patient deletes their events. It is **one-way**: the app
writes to Google and never reads changes back, so editing an event in Google Calendar changes nothing
in the app (each event's description says so). Completing an appointment leaves its event alone.

The database always comes first: the app saves the change, then calls Google. If Google can't be reached
(no internet, wrong key, API error), the change is still saved and the page shows a yellow warning. A booked
future appointment that has no event yet shows **Not in calendar** in the appointment list, with a
**Sync to calendar** button (admin, staff) to try again.

The event title is the type and the patient's name ("Treatment: Fatma Ali Ibrahim"), 30 minutes from the
appointment time in the clinic's time zone (Africa/Cairo). Events are tagged in their private extended
properties (`source = hospital-info-system`, `appointmentId`), so the app only ever deletes its own events.
All Google code is in `Calendar/GoogleCalendarSync.cs`.

### Running without Google (sync off)

Set `"Enabled": false` in the `GoogleCalendar` section of `appsettings.Development.json`, or leave the
key file out. The app then runs normally and logs one line at startup, for example
`Google Calendar sync is OFF (GoogleCalendar:Enabled is false).`

### One-time Google setup (only the person who demonstrates the sync)

1. In the [Google Cloud console](https://console.cloud.google.com/), create a project and **enable the
   Google Calendar API** (*APIs & Services* → *Library*).
2. Create a **service account** (*IAM & Admin* → *Service accounts*). It needs no project roles.
3. On the service account, *Keys* → *Add key* → *JSON*. Save the file **outside the repo** (for example
   `D:\...\secrets\`). It is a password: never commit, share or paste it.
4. In Google Calendar (your own account), create one test calendar per seeded dentist. For each one:
   *Settings and sharing* → *Share with specific people* → add the service account's email
   (`...@...iam.gserviceaccount.com`) with **Make changes to events**. Copy the **Calendar ID** from
   *Integrate calendar*.
5. Fill in `appsettings.Development.json`:

   ```json
   "GoogleCalendar": {
     "Enabled": true,
     "KeyFilePath": "D:/path/outside/the/repo/your-key.json",
     "TimeZone": "Africa/Cairo",
     "DemoViewerEmail": "your.gmail@gmail.com",
     "SeedDoctorCalendars": {
       "dr.dina@hospital.test": "<calendar id 1>@group.calendar.google.com",
       "dr.karim@hospital.test": "<calendar id 2>@group.calendar.google.com",
       "dr.hoda@hospital.test": "<calendar id 3>@group.calendar.google.com",
       "dr.amr@hospital.test": "<calendar id 4>@group.calendar.google.com"
     }
   }
   ```

6. Run `dotnet run -- --reset-db`. The startup log says `Google Calendar sync is ON` and how many events it created.

### What happens on reset

After `--reset-db` (and on first setup) the app sets each seeded doctor's `calendar_id` from
`SeedDoctorCalendars`, **deletes the events it created earlier** in those calendars (only events tagged
`source = hospital-info-system`; nothing else is touched), and creates one event for every future booked
appointment. So after each reset the calendars show exactly the app's upcoming appointments, with no
duplicates. Calendars made for doctors added through `/Users` are not deleted by a reset (their doctors
are gone from the database afterwards); delete them in Google if you don't need them.

### New doctors get their own calendar

When the admin creates a doctor at `/Users`, the app creates a calendar named
"Dr. {name} – Dental Clinic" (owned by the service account, in the clinic's time zone), shares it
read-only with the doctor's email and with `DemoViewerEmail`, and stores its id in `doctors.calendar_id`.
The admin can untick "Create Google Calendar for this doctor" on the form (the doctor fields only show
when the role is Doctor). If Google fails, the doctor is still created, without a calendar, and the admin
sees a warning. For any doctor without a calendar (unticked, failed, or a seeded doctor that has no entry in
`SeedDoctorCalendars`), the admin gets a **Create Google Calendar** button on the doctor's profile: it
creates and shares the calendar the same way and adds the doctor's upcoming bookings to it. Each
doctor's profile shows "Synced with Google Calendar" (with a link to the calendar) or "No calendar" to
admin, staff and the doctor.

## Login accounts

Created by `Data/DatabaseInitializer.cs` when the `users` table is empty (so after every reset).

| Email                    | Password      | Role    | Lands on     | Linked to                                         |
|--------------------------|---------------|---------|--------------|---------------------------------------------------|
| `admin@hospital.test`    | `Admin123!`   | admin   | `/Patients`  |                                                   |
| `staff@hospital.test`    | `Staff123!`   | staff   | `/Patients`  |                                                   |
| `dr.dina@hospital.test`  | `Doctor123!`  | doctor  | `/Appointments` | Dr. Dina Abdelmalek (General Dentistry)           |
| `dr.karim@hospital.test` | `Doctor123!`  | doctor  | `/Appointments` | Dr. Karim Nassar (Orthodontics)                   |
| `dr.hoda@hospital.test`  | `Doctor123!`  | doctor  | `/Appointments` | Dr. Hoda Fawzy (Endodontics)                      |
| `dr.amr@hospital.test`   | `Doctor123!`  | doctor  | `/Appointments` | Dr. Amr Seif (Oral Surgery)                       |
| `patient@hospital.test`  | `Patient123!` | patient | `/MyProfile` | Ahmed Mohamed Hassan, the first seeded patient    |

The doctor and patient accounts are linked by email: `seed.sql` gives those doctor and patient rows the
same email, and the app sets their `user_id`. Patients can also create their own account at `/register`,
and the admin can create staff and doctor accounts at `/Users`.

These are development accounts only.

## Project structure

```
Hospital-Information-System/
├── App_Data/patient-files/       # PRIVATE patient files (git-ignored, not served)
├── Calendar/
│   └── GoogleCalendarSync.cs     # all Google Calendar API calls (one-way sync, optional)
├── database/
│   ├── schema.sql                # creates all tables (source of truth for the DB)
│   └── seed.sql                  # sample patients, dentists, appointments, visits, messages
├── Controllers/
│   ├── AccountController.cs      # /login, /logout, /register, /access-denied
│   ├── AppointmentsController.cs # appointment list, book, reschedule, cancel, complete
│   ├── ContactController.cs      # /Contact: public contact form and thank-you page
│   ├── DashboardController.cs    # /Dashboard: admin statistics from raw SQL queries
│   ├── DoctorsController.cs      # /Doctors: public list and profiles, edit (admin or the doctor)
│   ├── HomeController.cs         # "/" public home page, error page
│   ├── MessagesController.cs     # /Messages: contact-form inbox for admin and staff
│   ├── MyProfileController.cs    # /MyProfile, the logged-in patient's profile
│   ├── PatientFilesController.cs # upload, download (permission check), delete patient files
│   ├── PatientsController.cs     # patient list, details (profile), create/edit/delete
│   └── UsersController.cs        # /Users: admin lists users, creates staff/doctor accounts
├── Data/
│   ├── AppDbContext.cs           # EF Core mapping + unique-violation helper and constraint names
│   ├── DatabaseInitializer.cs    # creates the database, tables and login accounts at startup
│   └── UploadedFiles.cs          # checking, saving and deleting photos and patient files
├── Domain/                       # classes that map to database tables (User, Patient, Appointment, ...)
├── Models/                       # form and view models (AppointmentInput, DashboardViewModel, ...)
│                                 # and Paging.cs (reads the per-page number, clamped to 1..100)
├── Views/
│   ├── Shared/_Layout.cshtml     # header (navigation depends on the role) + page frame
│   ├── Shared/_PatientProfile.cshtml # profile sections shared by Patients/Details and MyProfile
│   ├── Account/                  # login, register, access denied
│   ├── Appointments/             # Index, Create, Reschedule, Complete
│   ├── Contact/                  # Index (form), Thanks
│   ├── Dashboard/                # Index, _BarChart (one CSS bar chart)
│   ├── Doctors/                  # Index, Details, Edit
│   ├── Home/                     # Index (public home page)
│   ├── Messages/                 # Index (inbox)
│   ├── MyProfile/                # the patient's profile (or "not linked" message)
│   ├── Patients/                 # Index, Details, Create, Edit
│   └── Users/                    # Index, Create
├── wwwroot/
│   ├── css/site.css              # the only stylesheet
│   ├── images/no-photo.svg       # placeholder when a patient or doctor has no photo
│   └── uploads/                  # uploaded photos: patients/ and doctors/ (public, git-ignored)
├── Program.cs                    # app setup: database, login cookie, calendar sync, routing
└── README.md
```
