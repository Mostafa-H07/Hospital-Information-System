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

### 1. Create the database

Create an empty database named `hospital_db`.

- **pgAdmin:** right-click *Databases* → *Create* → *Database…*, name it `hospital_db`, then *Save*.
- **psql:** `psql -U postgres -c "CREATE DATABASE hospital_db;"`

### 2. Create the tables and sample data

Run `database/schema.sql` first, then `database/seed.sql`.

- **pgAdmin:** select `hospital_db`, open *Tools* → *Query Tool*, open the file (folder icon), and run it (F5).
  Do this for `schema.sql` first, then for `seed.sql`.
- **psql** (from the repo folder):

  ```bash
  psql -U postgres -d hospital_db -f database/schema.sql
  psql -U postgres -d hospital_db -f database/seed.sql
  ```

`schema.sql` drops and recreates every table, so you can run it again at any time to start fresh
(this deletes all data). Afterwards, run `seed.sql` again and restart the app.

### 3. Set your connection string

Copy `appsettings.Development.example.json` to `appsettings.Development.json` and replace
`YOUR_PASSWORD` with your PostgreSQL password.

```powershell
copy appsettings.Development.example.json appsettings.Development.json
```

`appsettings.Development.json` is git-ignored, so each of us keeps our own password and we never get merge
conflicts over it.

### 4. Run

```bash
dotnet run
```

Open the URL it prints (http://localhost:5133). On first start the app creates the two login
accounts if the `users` table is empty.

If the console shows *"Database tables not found…"* or *"Could not connect to the database…"*, go back
to steps 2 and 3.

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
│   └── StaffSeeder.cs        # creates the login accounts at startup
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
