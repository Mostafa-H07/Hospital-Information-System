# Hospital Information System

A Database Systems course project by a team of 4 students. It's a small hospital information system
for a **dental clinic**, built with ASP.NET Core MVC and PostgreSQL.

**Phase 1** covers staff login and patient management (register, list, edit, delete).
**Phase 2** (in progress) adds roles (admin, staff, doctor, patient), patient self-registration,
admin account management, dentists, appointments, visit records, patient files and contact messages.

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

Open the URL it prints (http://localhost:5133) and log in with one of the accounts below.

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
`wwwroot/uploads/patients/` and `wwwroot/uploads/patient-files/`. Use it after a schema change, or to get
the sample data back. (`dotnet run --reset-db`, without the `--`, also works if your SDK passes it on.)

A successful reset prints one line with the row counts:

```
Database reset from schema.sql and seed.sql: 50 patients, 4 doctors, 120 appointments, 92 visits, 5 contact messages.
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

## Login accounts

Created by `Data/DatabaseInitializer.cs` when the `users` table is empty (so after every reset).

| Email                    | Password      | Role    | Lands on     | Linked to                                         |
|--------------------------|---------------|---------|--------------|---------------------------------------------------|
| `admin@hospital.test`    | `Admin123!`   | admin   | `/Patients`  |                                                   |
| `staff@hospital.test`    | `Staff123!`   | staff   | `/Patients`  |                                                   |
| `dr.dina@hospital.test`  | `Doctor123!`  | doctor  | `/Patients`  | Dr. Dina Abdelmalek (General Dentistry)           |
| `dr.karim@hospital.test` | `Doctor123!`  | doctor  | `/Patients`  | Dr. Karim Nassar (Orthodontics)                   |
| `dr.hoda@hospital.test`  | `Doctor123!`  | doctor  | `/Patients`  | Dr. Hoda Fawzy (Endodontics)                      |
| `dr.amr@hospital.test`   | `Doctor123!`  | doctor  | `/Patients`  | Dr. Amr Seif (Oral Surgery)                       |
| `patient@hospital.test`  | `Patient123!` | patient | `/MyProfile` | Ahmed Mohamed Hassan, the first seeded patient    |

The doctor and patient accounts are linked by email: `seed.sql` gives those doctor and patient rows the
same email, and the app sets their `user_id`. Patients can also create their own account at `/register`,
and the admin can create staff and doctor accounts at `/Users`.

These are development accounts only.

## Project structure

```
Hospital-Information-System/
├── database/
│   ├── schema.sql              # creates all tables (source of truth for the DB)
│   └── seed.sql                # sample patients, dentists, appointments, visits, messages
├── Controllers/
│   ├── AccountController.cs    # /login, /logout, /register, /access-denied
│   ├── HomeController.cs       # "/" -> login (which forwards to the role's start page), error page
│   ├── MyProfileController.cs  # /MyProfile, the patient's page (placeholder)
│   ├── PatientsController.cs   # patient list (page size) + create/edit/delete
│   └── UsersController.cs      # /Users: admin lists users, creates staff/doctor accounts
├── Data/
│   ├── AppDbContext.cs         # EF Core mapping + duplicate-email helper
│   ├── DatabaseInitializer.cs  # creates the database, tables and login accounts at startup
│   └── UploadedFiles.cs        # saving/deleting uploaded photos and patient files
├── Domain/                     # classes that map to database tables (User, Patient, Doctor, ...)
├── Models/                     # form and view models (LoginInput, RegisterInput, PatientInput, ...)
├── Views/
│   ├── Shared/_Layout.cshtml   # header (navigation depends on the role) + page frame
│   ├── Account/                # login, register, access denied
│   ├── MyProfile/              # patient placeholder page
│   ├── Patients/               # Index, Create, Edit
│   └── Users/                  # Index, Create
├── wwwroot/
│   ├── css/site.css            # the only stylesheet
│   ├── images/no-photo.svg     # placeholder when a patient has no photo
│   └── uploads/                # patients/ (photos) and patient-files/ (git-ignored)
├── Program.cs                  # app setup: database, login cookie, routing
└── README.md
```
