# Task: Build the Phase 1 skeleton for our Hospital Information System

You are working in our team's GitHub repo `Hospital-Information-System` (currently empty or near-empty). This is a **university Database Systems course project** for a team of 4 students, not a production system. Build the project skeleton, the database scripts, working login/logout, and a `CONVENTIONS.md` that the other three teammates will follow when they implement the patient features.

## Guiding principles (read first, apply everywhere)

- **Simple and readable over abstract.** No repository/service layers, no interfaces for single implementations, no generic helpers. Controllers use the `DbContext` directly. A reader should be able to follow an action top to bottom without jumping through many small functions. Small private helper methods are fine when they remove real duplication.
- **Follow standard ASP.NET Core MVC conventions** (Controllers / Views / Models folders, conventional routing, tag helpers, Post-Redirect-Get, antiforgery on POST forms).
- **No frontend frameworks.** No Bootstrap, no jQuery, no npm, no JS libraries. Server-rendered Razor views plus one hand-written `site.css`. The only JavaScript allowed is the one-line `confirm()` used for delete.
- **Comment the "why"** briefly where a student might not know it (e.g. why we redirect after POST, why `[Authorize]` is on the controller). Don't comment the obvious.

## Tech stack

- .NET 10, ASP.NET Core MVC (`dotnet new mvc`, then strip Bootstrap/jQuery and the default template content)
- PostgreSQL
- EF Core 10 with `Npgsql.EntityFrameworkCore.PostgreSQL`
- `EFCore.NamingConventions` (use the version compatible with EF Core 10) with `UseSnakeCaseNamingConvention()` so C# `FullName` maps to SQL `full_name`
- `PasswordHasher<User>` from `Microsoft.AspNetCore.Identity` (part of the ASP.NET Core shared framework; do NOT add full ASP.NET Core Identity)
- Built-in cookie authentication (`AddAuthentication().AddCookie()`)

## Database: SQL scripts are the source of truth (no EF migrations)

The schema is created by hand-written SQL scripts. EF Core only **maps** to the existing tables. Do not add migrations, do not call `EnsureCreated()` or `Migrate()`.

Create `database/schema.sql` (drops and recreates the tables, so it can be re-run on a dev database):

The schema includes the Phase 2 tables (`departments`, `doctors`, `appointments`, based on our professor's SmallHospital demo) so the whole database exists from the start. Phase 1 only uses `users` and `patients`. Tables are dropped in reverse dependency order so the script can be re-run.

```sql
DROP TABLE IF EXISTS appointments;
DROP TABLE IF EXISTS doctors;
DROP TABLE IF EXISTS departments;
DROP TABLE IF EXISTS patients;
DROP TABLE IF EXISTS users;

CREATE TABLE users (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE,
    password_hash  TEXT         NOT NULL,
    role           VARCHAR(20)  NOT NULL DEFAULT 'staff'
);

CREATE TABLE patients (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    date_of_birth  DATE         NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE,
    phone          VARCHAR(20)  NOT NULL,
    city           VARCHAR(100),
    photo_path     VARCHAR(260),
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE TABLE departments (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name           VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE doctors (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE,
    phone          VARCHAR(20),
    specialty      VARCHAR(100),
    department_id  INTEGER REFERENCES departments (id) ON DELETE SET NULL
);

CREATE TABLE appointments (
    id               INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    patient_id       INTEGER      NOT NULL REFERENCES patients (id) ON DELETE RESTRICT,
    doctor_id        INTEGER      NOT NULL REFERENCES doctors (id)  ON DELETE RESTRICT,
    visit_datetime   TIMESTAMPTZ  NOT NULL,
    status           VARCHAR(20)  NOT NULL DEFAULT 'booked'
                     CHECK (status IN ('booked', 'completed', 'cancelled')),
    notes            TEXT,
    created_at       TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE INDEX ix_appointments_visit_datetime ON appointments (visit_datetime);
CREATE INDEX ix_appointments_patient_id     ON appointments (patient_id);
CREATE INDEX ix_appointments_doctor_id      ON appointments (doctor_id);
```

Add a short comment block at the top of `schema.sql` explaining each table and any non-obvious choice (date_of_birth instead of age because age goes stale; photo_path stores only the path, the file lives in `wwwroot/uploads/patients/`; photo_path is nullable so a missing file shows a placeholder instead of breaking; RESTRICT on appointments so a patient or doctor with appointment history can't be silently deleted; the indexes support looking up appointments by date, patient and doctor; the CHECK keeps status to known values). Note in the comment that the Phase 2 tables may still change once the department and workflow are chosen.

Map only `users` and `patients` in EF Core for now. The Phase 2 tables get entity classes in Phase 2.

Create `database/seed.sql` with:
- 50 realistic sample patients (Egyptian names, varied dates of birth, unique emails, Egyptian phone numbers like `+20 10 1234 5678`, some with a city and some without), all with `photo_path` NULL. 50 rows gives 5 pages at 10 per page.
- 3 departments and 6 doctors spread across them (Egyptian names, unique emails).
- No appointments yet. **Do not put users in seed.sql** — see the staff seeder below.

### EF Core mapping

- `Domain/User.cs` and `Domain/Patient.cs`: plain entity classes matching the tables. `DateOfBirth` is `DateOnly`, `CreatedAt` is `DateTime` (UTC), `City` and `PhotoPath` are nullable.
- `Data/AppDbContext.cs`: `DbSet<User> Users`, `DbSet<Patient> Patients`. Configure in `OnModelCreating` only what conventions can't infer: `CreatedAt` is database-generated (`HasDefaultValueSql("now()")` / `ValueGeneratedOnAdd`), `Role` has default `'staff'`. Keep it short; constraints live in `schema.sql`.
- Register with `UseNpgsql(...)` + `UseSnakeCaseNamingConvention()`. Connection string name: `HospitalDb`.
- Add a small static helper on `AppDbContext`, e.g. `IsUniqueViolation(DbUpdateException error, string constraintName)`, that checks `PostgresException` with `SqlState == PostgresErrorCodes.UniqueViolation`. Teammates will use it to show "This email is already registered" instead of crashing. Use the actual default constraint name PostgreSQL generates for the email UNIQUE (`patients_email_key`, `users_email_key`) and expose them as constants.

### Staff seeder (C#, runs at startup)

`Data/StaffSeeder.cs`: on startup, if the `users` table is empty, insert two accounts, hashing passwords with `PasswordHasher<User>`:
- `admin@hospital.test` / `Admin123!`, role `admin`, name "Admin User"
- `staff@hospital.test` / `Staff123!`, role `staff`, name "Staff User"

If the `users` table does not exist (scripts not run yet), catch that specific error and log a clear message: "Database tables not found. Run database/schema.sql (and optionally database/seed.sql) first." Don't crash with an unreadable stack trace.

### Connection string

- `appsettings.json`: no real password. Leave `HospitalDb` as a placeholder.
- `appsettings.Development.json` is **git-ignored**; commit `appsettings.Development.example.json` with `Host=localhost;Port=5432;Database=hospital_db;Username=postgres;Password=YOUR_PASSWORD`. Each teammate copies it and sets their own password. This avoids merge conflicts over passwords.

## Authentication (fully implement this)

- Cookie auth: `LoginPath = "/login"`, `LogoutPath = "/logout"`, `AccessDeniedPath = "/login"`, sliding expiration, reasonable timeout (e.g. 8 hours). `app.UseAuthentication()` and `app.UseAuthorization()` in the right order.
- `Controllers/AccountController.cs` with attribute routes:
  - `GET /login` — show the form. If already signed in, redirect to the patient list.
  - `POST /login` — validate `LoginInput` (`Email` required + `[EmailAddress]`, `Password` required). Look up the user by email (case-insensitive), verify with `PasswordHasher`. On failure: one generic error "Email or password is incorrect." and redisplay. On success: `SignInAsync` with claims `NameIdentifier` (id), `Name` (full name), `Email`, `Role`; then redirect to a local `returnUrl` if present (`Url.IsLocalUrl`), else to the patient list.
  - `POST /logout` — `SignOutAsync`, redirect to `/login`. Logout is a POST form button in the header (with antiforgery), not a GET link.
- Put `[Authorize]` on `PatientsController` (class level). Add a comment explaining that this one attribute protects every action in the controller.
- `[AutoValidateAntiforgeryToken]` globally (via `AddControllersWithViews(options => options.Filters.Add(...))`) so no one forgets it.
- `HomeController.Index` simply redirects to the patient list for now (Phase 2 will replace it with a public home page). Keep the default error page wiring if it's simple.

## Patients: shared pieces built now, features left as TODOs

The other teammates will implement these. Build the shared parts so everyone codes against the same rules:

- `Models/PatientInput.cs` — the single input model used by **both** Create and Edit:
  - `FullName`: required, max 100
  - `DateOfBirth`: required, `DateOnly?` (nullable so "required" works), `[DataType(DataType.Date)]`
  - `Email`: required, `[EmailAddress]`, max 254
  - `Phone`: required, max 20, regex allowing an optional leading `+`, digits and spaces, 7–20 chars, friendly error message
  - `City`: optional, max 100
  - `Photo`: `IFormFile?` (required on Create is checked in the controller, optional on Edit)
  - `[Display(Name = ...)]` labels on every property
- `Models/PatientListViewModel.cs` — `Patients` (list), `Page`, `TotalPages`, `TotalCount`, page size constant `10`.
- `Controllers/PatientsController.cs` — conventional routes (`/Patients`, `/Patients/Create`, `/Patients/Edit/5`, `POST /Patients/Delete/5`). Create the action methods with correct signatures, attributes (`[HttpGet]`/`[HttpPost]`), and `AppDbContext` injected, but leave the bodies as clearly marked TODOs that list exactly what to implement (taken from the rules below) and return a sensible placeholder so the app still builds and runs. Do implement the two small private photo helpers (save and delete) in this controller since Create, Edit and Delete all need them:
  - Allowed: `.jpg`, `.jpeg`, `.png` (check extension AND content type), max 2 MB. Return a validation error message rather than throwing.
  - Save as `{Guid}{ext}` under `wwwroot/uploads/patients/`; the stored `PhotoPath` is the web path `/uploads/patients/{file}`.
  - Delete removes the file if it exists, ignores it if missing.
- Views `Views/Patients/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`: create them with the correct `@model`, title, and a short TODO comment describing what goes there. Create/Edit forms need `enctype="multipart/form-data"` — put the form skeleton in so nobody forgets it.
- `wwwroot/uploads/patients/.gitkeep` committed; uploaded files git-ignored.
- `wwwroot/images/no-photo.svg`: a simple neutral person silhouette placeholder.

Feature rules to write into the TODOs and into CONVENTIONS.md:
- **Register (Create):** validate, require a photo, check DOB is not in the future, save photo, insert patient, catch duplicate email → field error on Email. On success: `TempData["Status"] = "Patient registered."` and redirect to Index.
- **List (Index):** `?page=n`, clamp to valid range, order by `Id`, `Skip/Take` 10, show photo thumbnail (or `no-photo.svg`), ID, name, DOB, email, phone, Edit link, Delete button. "Page X of Y" with Previous/Next. "+ Register patient" button. Show `TempData["Status"]` if present.
- **Edit:** load by id (404 if missing), prefill `PatientInput`, show current photo; uploading a new photo replaces it (delete the old file after the DB save succeeds). Same validation and duplicate-email handling as Create.
- **Delete:** POST form per row with `onclick="return confirm('Delete this patient? This cannot be undone.')"`. Delete the row, then the photo file, set a status message, redirect back to the same page of the list (pass `page`).

## Layout and styling

- One `Views/Shared/_Layout.cshtml` used by every page (`_ViewStart`). Header: app name "Hospital Information System" (department name will be added later), and when signed in: a "Patients" nav link, the signed-in user's name, and the Logout button. On the login page (not signed in) show only the app name.
- A shared `_StatusMessage` partial (or a few lines in the layout) that shows `TempData["Status"]`.
- `wwwroot/css/site.css`, hand-written, small and readable, with CSS custom properties at the top. Look: clean, light, card-based, teal primary (`#125f57`) similar to our professor's sketch. Provide a small, documented set of classes that teammates must reuse: `.card`, `.btn`, `.btn-primary`, `.btn-danger`, `.btn-link`, `.form-grid` (two columns on desktop, one on mobile), `.field`, `.field-error`, `.validation-summary`, `.status`, `.table`, `.thumb` (40px round, `object-fit: cover`), `.pagination`, `.page-header` (title left, action button right). Include one mobile breakpoint; tables scroll horizontally on small screens.
- Login page: centered card with Email, Password, "Log in" button, validation summary.

## Documentation

1. **`README.md`** — what the project is, prerequisites (.NET 10 SDK, PostgreSQL), setup steps: create database `hospital_db`, run `schema.sql` then `seed.sql` (show both the pgAdmin way and `psql -d hospital_db -f database/schema.sql`), copy the example dev settings and set the password, `dotnet run`, the seeded login accounts. Short "project structure" tree.
2. **`CONVENTIONS.md`** — the team guideline. Keep it practical and short enough that people actually read it:
   - Folder layout and what goes where (Domain = DB entities, Models = form/view models, never bind a form directly to a Domain entity).
   - **The standard action pattern** with a complete short code example: GET shows the form → POST checks `ModelState.IsValid` → on error `return View(input)` → on success save, set `TempData["Status"]`, `RedirectToAction` (and one sentence on why: refresh won't resubmit).
   - Database rules: schema changes go in `schema.sql` first, then the entity class; tell the team in the group chat; never edit the DB by hand without updating the script. Use EF Core for normal CRUD; use raw SQL (`Database.SqlQuery`/`ExecuteSql` with interpolated parameters, never string concatenation) only for reports or bulk work; `ExecuteUpdateAsync`/`ExecuteDeleteAsync` exist for bulk updates/deletes. How to catch the duplicate-email error with the helper.
   - Naming: `snake_case` in SQL, `PascalCase` in C#, views named after actions, async methods end in `Async`, pass `CancellationToken` on DB calls.
   - Views & CSS: always use the shared layout and the listed CSS classes; use tag helpers (`asp-for`, `asp-action`, `asp-validation-for`); no inline styles, no new CSS files or frameworks without asking the team.
   - Feature rules for Register / List / Edit / Delete (the list above) and photo rules.
   - Git workflow: one branch per feature (`feature/patient-register`, `feature/patient-list`, `feature/patient-edit-delete`), pull `main` before starting, small commits, open a PR, someone else reviews, nobody pushes to `main` directly, never commit `appsettings.Development.json` or uploaded photos.
   - Who owns what (leave a table with feature → owner, owner names blank).

## Files to ignore

`.gitignore` from `dotnet new gitignore`, plus `appsettings.Development.json` and `wwwroot/uploads/patients/*` except `.gitkeep`.

## Before you finish

- `dotnet build` with zero warnings you introduced.
- If PostgreSQL is available locally, run `schema.sql` and `seed.sql`, start the app, and confirm: unauthenticated `/Patients` redirects to `/login`; both seeded accounts can log in; logout ends the session (back button + refresh does not get back in); wrong password shows the generic error; the app shows the friendly message if tables are missing.
- Do not implement the patient feature bodies — those belong to teammates. Their TODOs must be specific enough to implement without asking.
- Summarise what you built, the login credentials, and anything you could not verify.
