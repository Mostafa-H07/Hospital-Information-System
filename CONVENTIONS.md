# Team conventions

The rules we all follow so our code fits together. Read this before your first commit. If a rule
gets in your way, raise it in the group chat. Don't quietly break it.

**Simple and readable beats clever.** Controllers use `AppDbContext` directly: no repositories, no
service layers, no interfaces with a single implementation. Someone should be able to read an action from top to bottom.

---

## 1. Where things go

| Folder         | What goes in it                                                                |
|----------------|--------------------------------------------------------------------------------|
| `database/`    | `schema.sql` (all tables) and `seed.sql` (sample data). The DB source of truth. |
| `Domain/`      | Classes that map 1:1 to tables (`User`, `Patient`). Only properties.            |
| `Models/`      | Form models (`PatientInput`) and view models (`PatientListViewModel`).          |
| `Data/`        | `AppDbContext` and `DatabaseInitializer` (sets up the DB at startup).          |
| `Controllers/` | One controller per area (`PatientsController`).                               |
| `Views/<Controller>/` | One view per action, named after the action (`Create.cshtml`).          |
| `wwwroot/`     | `css/site.css`, images, uploaded photos.                                       |

**Never bind a form directly to a `Domain` class.** Forms post a model from `Models/` (e.g. `PatientInput`),
and the controller copies the fields onto the entity. Otherwise a user could post extra fields
like `Id` or `PhotoPath` and EF would save them.

## 2. The standard action pattern

Every form follows the same pattern: GET shows the form. POST validates. On an error, show the form again. On success, save, set a
status message and redirect.

```csharp
// GET /Departments/Create
[HttpGet]
public IActionResult Create()
{
    return View(new DepartmentInput());
}

// POST /Departments/Create
[HttpPost]
public async Task<IActionResult> Create(DepartmentInput input, CancellationToken cancellationToken)
{
    // Extra checks the attributes can't express go here, BEFORE IsValid:
    // ModelState.AddModelError(nameof(DepartmentInput.Name), "...");

    if (!ModelState.IsValid)
    {
        return View(input);              // same view, the user's input and the error messages
    }

    var department = new Department { Name = input.Name.Trim() };
    _db.Departments.Add(department);
    await _db.SaveChangesAsync(cancellationToken);

    TempData["Status"] = "Department created.";
    return RedirectToAction(nameof(Index));
}
```

**Why redirect after a successful POST?** If the POST returned a page directly, pressing refresh would
submit the form again and create a duplicate. After a redirect, refresh only repeats the harmless GET.
This is called Post-Redirect-Get.

- `TempData["Status"]` is shown once by the layout (`_StatusMessage` partial), then disappears.
- Antiforgery is checked on **every** POST automatically (global filter in `Program.cs`). Forms built
  with `<form asp-action="...">` include the token. Don't write raw `<form action="/...">`.
- Every action that needs login is protected by `[Authorize]` on the controller class.

## 3. Database rules

- **Schema changes go in `database/schema.sql` first**, then you update the entity class in `Domain/`.
  Then run `dotnet run -- --reset-db` to apply it. **This deletes all data** in your database and the
  uploaded photos, and reloads the sample data from `seed.sql`. Post in the group chat so everyone
  does the same. A plain `dotnet run` never re-runs the scripts once the tables exist.
  There are no EF migrations. Never call `EnsureCreated()` or `Migrate()`.
- **Never change the database by hand** (pgAdmin, psql) without also putting the change in the script.
  Otherwise your database no longer matches everyone else's.
- Use **EF Core** (`_db.Patients...`) for normal create/read/update/delete.
- Use **raw SQL** only for reports or bulk work, and only with interpolated parameters:
  ```csharp
  // OK: {city} becomes a real SQL parameter
  var rows = await _db.Database.SqlQuery<CityCount>(
      $"SELECT city, count(*) AS total FROM patients WHERE city = {city} GROUP BY city")
      .ToListAsync(cancellationToken);
  await _db.Database.ExecuteSqlAsync($"UPDATE patients SET city = NULL WHERE city = {oldName}", cancellationToken);

  // NEVER: string concatenation, which allows SQL injection
  // _db.Database.ExecuteSqlRaw("... WHERE city = '" + city + "'");
  ```
- For bulk updates/deletes without loading rows, EF Core has `ExecuteUpdateAsync` / `ExecuteDeleteAsync`:
  ```csharp
  await _db.Patients.Where(p => p.City == "").ExecuteUpdateAsync(s => s.SetProperty(p => p.City, (string?)null), cancellationToken);
  ```
- **Duplicate email:** the database enforces `UNIQUE`. Catch the error and show it on the field, don't
  let the page crash:
  ```csharp
  try
  {
      await _db.SaveChangesAsync(cancellationToken);
  }
  catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientsEmailUnique))
  {
      ModelState.AddModelError(nameof(PatientInput.Email), "This email is already registered.");
      return View(input);
  }
  ```
  Store emails **trimmed and lower-case** (`input.Email.Trim().ToLower()`). Mail providers treat
  `Ali@x.com` and `ali@x.com` as the same inbox, but UNIQUE compares exact strings, so one person could
  otherwise register twice. The database enforces this: `users` and `patients` have
  `CHECK (email = lower(email))`, so forgetting `ToLower()` fails straight away with a check-constraint
  error instead of saving a bad row. Lower-case the email when you **search** for it too.

## 4. Naming

- SQL: `snake_case` (`full_name`, `date_of_birth`). C#: `PascalCase` (`FullName`). The mapping between them
  is automatic (`UseSnakeCaseNamingConvention()`).
- Views are named after their action (`Edit` action → `Views/Patients/Edit.cshtml`).
- Async methods end in `Async` (`SavePhotoAsync`).
- Add a `CancellationToken cancellationToken` parameter to actions that use the database, and pass it to every
  DB call (`ToListAsync(cancellationToken)`, `SaveChangesAsync(cancellationToken)`). If the user closes
  the page, the query stops.

## 5. Views and CSS

- Every page uses the shared layout (automatic through `_ViewStart.cshtml`). Don't add `<html>`/`<head>` to a view.
- Use tag helpers: `asp-for`, `asp-action`, `asp-controller`, `asp-route-id`, `asp-validation-for`,
  `asp-validation-summary`. Don't hard-code URLs or `name="..."` attributes.
- Only use the classes in `wwwroot/css/site.css` (they are listed at the top of that file):
  `.card`, `.btn`, `.btn-primary`, `.btn-danger`, `.btn-link`, `.form-grid`, `.field`, `.field-error`,
  `.validation-summary`, `.status`, `.table`, `.table-scroll`, `.thumb`, `.pagination`, `.page-header`, `.inline-form`.
- **No inline styles, no new CSS files, no Bootstrap/jQuery/npm or other libraries** without asking the
  team. The only JavaScript is the `confirm()` on Delete buttons.
- Form field markup:
  ```html
  <div class="field">
      <label asp-for="Email"></label>
      <input asp-for="Email" />
      <span asp-validation-for="Email" class="field-error"></span>
  </div>
  ```

## 6. Patient feature rules

Shared pieces that already exist: `PatientInput` (used by Create **and** Edit), `PatientListViewModel`
(page size 10), and the photo helpers `SavePhotoAsync` / `DeletePhoto` in `PatientsController`.
Each action has a step-by-step TODO.

### Register (Create)
- Validate `PatientInput`. A **photo is required**. Date of birth can't be in the future.
- Save the photo, insert the patient, catch duplicate email → error on the Email field.
  If the insert fails, delete the photo you just saved.
- Success: `TempData["Status"] = "Patient registered."` → redirect to Index.

### List (Index)
- `?page=n`, clamped to `1..TotalPages` (bad numbers never error). `OrderBy(p => p.Id)`, `Skip/Take` 10.
- Columns: photo thumbnail (`.thumb`, or `/images/no-photo.svg` when `PhotoPath` is null), ID, name,
  date of birth, email, phone, Edit link, Delete button.
- "Page X of Y" with Previous/Next. "+ Register patient" button in the `.page-header`.
- `TempData["Status"]` is shown by the layout automatically.

### Edit
- Load by id; **404 if missing**. Prefill `PatientInput`, show the current photo.
- Same validation and duplicate-email handling as Create; photo is optional.
- A new photo replaces the old one: **delete the old file only after the DB save succeeds.**

### Delete
- A POST form per row (never a GET link), with
  `onclick="return confirm('Delete this patient? This cannot be undone.')"` on the button.
- Delete the row, then the photo file. Set a status message and redirect back to the same list page (`page`).

### Photo rules
- Allowed: `.jpg`, `.jpeg`, `.png`. Both the extension **and** the content type are checked. Max **2 MB**.
- Saved as `wwwroot/uploads/patients/{Guid}{ext}`. The DB stores the web path `/uploads/patients/{file}`.
- `SavePhotoAsync` adds a validation error and returns `null` for a bad file (it doesn't throw).
  `DeletePhoto` ignores files that are already gone.
- Forms with a file input **must** have `enctype="multipart/form-data"`.

## 7. Git workflow

1. `git checkout main && git pull` before starting anything.
2. One branch per feature: `feature/patient-register`, `feature/patient-list`, `feature/patient-edit-delete`.
3. Small commits with clear messages ("Add pagination to patient list").
4. Push your branch and open a Pull Request. **Someone else reviews it** before it's merged.
5. **Nobody pushes to `main` directly.**
6. Never commit `appsettings.Development.json` (your password) or uploaded photos. Both are git-ignored, so
   don't force-add them.

## 8. Who owns what

| Feature                          | Branch                         | Owner |
|----------------------------------|--------------------------------|-------|
| Skeleton, DB scripts, login      | `main`                         |Mostafa|
| Register patient (Create)        | `feature/patient-register`     |       |
| Patient list (Index, paging)     | `feature/patient-list`         |       |
| Edit + Delete patient            | `feature/patient-edit-delete`  |       |
