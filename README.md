# Hospital Information System

A Database Systems course project by a team of 4 students. It's a small hospital web app built with
ASP.NET Core MVC and PostgreSQL.

**Phase 1** covers staff login and patient management (register, list, edit, delete).
**Phase 2** will add departments, doctors and appointments. Their tables are already in the schema.

Before writing any code, read **[CONVENTIONS.md](CONVENTIONS.md)**.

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
`appsettings.Development.json` and that PostgreSQL is running.

## How the database is set up

The SQL scripts in `database/` are the single source of truth for the database. On every start,
`Data/DatabaseInitializer.cs` checks and, only if something is missing:

1. creates the `hospital_db` database,
2. runs `database/schema.sql`, then `database/seed.sql` (in one transaction) if the tables don't exist,
3. creates the two login accounts if the `users` table is empty.

When the tables already exist, the scripts are **not** run again, so your data survives restarts.

### Starting fresh

```bash
dotnet run -- --reset-db
```

This **deletes all data**: it re-runs `schema.sql` and `seed.sql` and deletes the uploaded photos in
`wwwroot/uploads/patients/`. Use it after a schema change, or to get the sample data back.

### Running the scripts by hand

You can still run the scripts yourself (stop the app first, and start it again afterwards so the
login accounts are recreated):

- **pgAdmin:** select `hospital_db`, open *Tools* → *Query Tool*, open the file (folder icon), and run it (F5).
  Do this for `schema.sql` first, then for `seed.sql`.
- **psql** (from the repo folder):

  ```bash
  psql -U postgres -d hospital_db -f database/schema.sql
  psql -U postgres -d hospital_db -f database/seed.sql
  ```

## Login accounts

| Email                 | Password    | Role  |
|-----------------------|-------------|-------|
| `admin@hospital.test` | `Admin123!` | admin |
| `staff@hospital.test` | `Staff123!` | staff |

These are development accounts only.

## Project structure

```
Hospital-Information-System/
├── database/
│   ├── schema.sql            # creates all tables (source of truth for the DB)
│   └── seed.sql              # sample patients, departments, doctors
├── Controllers/
│   ├── AccountController.cs  # /login, /logout
│   ├── HomeController.cs     # "/" → patient list, error page
│   └── PatientsController.cs # patient CRUD + photo helpers
├── Data/
│   ├── AppDbContext.cs       # EF Core mapping + duplicate-email helper
│   └── DatabaseInitializer.cs # creates the database, tables and login accounts at startup
├── Domain/                   # classes that map to database tables (User, Patient)
├── Models/                   # form and view models (LoginInput, PatientInput, ...)
├── Views/
│   ├── Shared/_Layout.cshtml # header + page frame used by every page
│   ├── Account/              # login page
│   └── Patients/             # Index, Create, Edit
├── wwwroot/
│   ├── css/site.css          # the only stylesheet
│   ├── images/no-photo.svg   # placeholder when a patient has no photo
│   └── uploads/patients/     # uploaded photos (git-ignored)
├── Program.cs                # app setup: database, login cookie, routing
├── README.md
└── CONVENTIONS.md            # team rules: read before coding
```
