# Hospital Information System

A Database Systems course project by a team of 4 students. It's a small hospital information system
for a **dental clinic**, built with ASP.NET Core MVC and PostgreSQL.

**Phase 1** covers staff login and patient management (register, list, edit, delete).
**Phase 2** (in progress) adds roles (admin, staff, doctor, patient), patient self-registration,
admin account management, appointments with the dental workflow (consultation → treatment →
follow-up), visit records, patient profiles with a history timeline, private patient files, a public
home page with a contact form, public doctor profiles, a messages inbox and an admin dashboard. All pages
work on phones (the navigation folds into a "Menu" button).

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
├── Program.cs                    # app setup: database, login cookie, routing
└── README.md
```
