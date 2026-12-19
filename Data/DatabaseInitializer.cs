using HospitalInformationSystem.Calendar;
using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalInformationSystem.Data;

// Runs once when the app starts (called from Program.cs) and makes sure the database is ready:
//   1. the database exists,
//   2. the tables and sample data exist (created from database/schema.sql and database/seed.sql),
//   3. the login accounts exist,
//   4. after a reset or first setup: the seeded doctors' Google Calendars show exactly the
//      app's upcoming appointments (only when calendar sync is on).
// The SQL scripts stay the single source of truth for the schema: this class only runs them.
// There are no EF Core migrations.
//
// Returns false when something went wrong (the error is already logged). Program.cs then stops
// the app, so we never serve pages on top of a database that is missing or out of date.
public static class DatabaseInitializer
{
    private static readonly string[] ScriptFiles = ["schema.sql", "seed.sql"];

    public static async Task<bool> InitializeAsync(AppDbContext db, IWebHostEnvironment env, ILogger logger,
        GoogleCalendarSync calendar, bool resetDatabase)
    {
        var connectionString = db.Database.GetConnectionString()!;

        try
        {
            // Step 1: create the database itself if it doesn't exist yet.
            await CreateDatabaseIfMissingAsync(connectionString, logger);

            // Step 2: create the tables and sample data if they are missing (or if a reset was asked for).
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            var scriptsRan = false;
            if (resetDatabase)
            {
                if (!await RunScriptsAsync(connection, env, logger))
                {
                    return false;
                }
                DeleteUploadedFiles(env);
                scriptsRan = true;
                logger.LogWarning("Database reset from schema.sql and seed.sql: {Counts}. Uploaded files were deleted.",
                    await CountRowsAsync(connection));
            }
            else if (!await TablesExistAsync(connection))
            {
                // Only when the tables are missing: schema.sql starts with DROP TABLE,
                // so running it on a database that has tables would delete all the data.
                if (!await RunScriptsAsync(connection, env, logger))
                {
                    return false;
                }
                logger.LogInformation("Created the tables and sample data from schema.sql and seed.sql: {Counts}.",
                    await CountRowsAsync(connection));
                scriptsRan = true;
            }

            // Step 3: create the login accounts if the users table is empty.
            await CreateAccountsIfMissingAsync(db, logger);

            // Step 4: the seeded data is new, so the calendars must be brought in line with it.
            if (scriptsRan)
            {
                await SyncSeedCalendarsAsync(db, calendar, logger);
            }
            return true;
        }
        catch (NpgsqlException ex)
        {
            // Wrong password, PostgreSQL not running, ... : one clear line instead of a stack trace.
            logger.LogError(
                "Could not connect to the database ({Message}). Check ConnectionStrings:HospitalDb in appsettings.Development.json and that PostgreSQL is running.",
                ex.Message);
            return false;
        }
    }

    // We can't connect to a database that doesn't exist, so we connect to "postgres"
    // (the maintenance database every PostgreSQL server has) and create ours from there.
    private static async Task CreateDatabaseIfMissingAsync(string connectionString, ILogger logger)
    {
        // Same server, user and password as HospitalDb; only the database name changes.
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseName = builder.Database!;
        builder.Database = "postgres";

        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        await using var check = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        check.Parameters.AddWithValue("name", databaseName);
        if (await check.ExecuteScalarAsync() != null)
        {
            return; // it already exists
        }

        // CREATE DATABASE can't take the name as a parameter. The name comes from our own
        // settings file, not from a user, and we quote it as an identifier ("..." with any " doubled).
        var quotedName = "\"" + databaseName.Replace("\"", "\"\"") + "\"";
        await using var create = new NpgsqlCommand($"CREATE DATABASE {quotedName}", connection);
        await create.ExecuteNonQueryAsync();
        logger.LogInformation("Created the database {Database}.", databaseName);
    }

    // to_regclass returns NULL when the table doesn't exist, so this check never throws.
    private static async Task<bool> TablesExistAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("SELECT to_regclass('public.users') IS NOT NULL", connection);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    // Runs schema.sql, then seed.sql, inside ONE transaction: if anything fails, PostgreSQL
    // undoes all of it, so the database is left exactly as it was before (old data included).
    // Returns false (after logging which file failed, and where) if a script has an error.
    private static async Task<bool> RunScriptsAsync(NpgsqlConnection connection, IWebHostEnvironment env, ILogger logger)
    {
        await using var transaction = await connection.BeginTransactionAsync();

        foreach (var fileName in ScriptFiles)
        {
            var path = Path.Combine(env.ContentRootPath, "database", fileName);
            if (!File.Exists(path))
            {
                logger.LogCritical("DATABASE SETUP FAILED: database/{File} was not found at {Path}. Nothing was changed.", fileName, path);
                return false;
            }
            var sql = await File.ReadAllTextAsync(path);

            // Run the statements one at a time, so when PostgreSQL rejects one we know which
            // (and where it starts in the file).
            foreach (var statement in SplitStatements(sql))
            {
                try
                {
                    await using var command = new NpgsqlCommand(statement.Text, connection, transaction);
                    await command.ExecuteNonQueryAsync();
                }
                catch (PostgresException ex)
                {
                    // Leaving without Commit rolls the whole transaction back, schema.sql included.
                    logger.LogCritical(
                        "DATABASE SETUP FAILED in database/{File}{Location}: {Message}{Detail}. " +
                        "Nothing was changed: the database still has its previous tables and data. Fix the script and run the command again.",
                        fileName,
                        DescribeErrorLocation(sql, statement, ex.Position),
                        ex.MessageText,
                        ex.Detail == null ? "" : $" ({ex.Detail})");
                    return false;
                }
            }
        }

        await transaction.CommitAsync();
        return true;
    }

    // Turns PostgreSQL's error position into " at line 42, statement starting at line 40".
    // PostgreSQL counts the position (1 = first character) from the start of the failing
    // statement, so we add where that statement starts in the file and count the line breaks.
    private static string DescribeErrorLocation(string sql, (string Text, int Start) statement, int position)
    {
        var statementLine = LineAt(sql, statement.Start);
        if (position <= 0)
        {
            return $" in the statement starting at line {statementLine}";
        }
        var errorLine = LineAt(sql, Math.Min(sql.Length, statement.Start + position - 1));
        return $" at line {errorLine} (statement starting at line {statementLine})";
    }

    private static int LineAt(string text, int offset)
    {
        return text.Take(offset).Count(c => c == '\n') + 1;
    }

    // Splits a script into its statements at each ';', and remembers where each one starts.
    // A ';' inside a 'string', a "quoted name" or a comment doesn't end a statement.
    // Our scripts don't use $$-quoted function bodies, so those aren't handled.
    private static List<(string Text, int Start)> SplitStatements(string sql)
    {
        var statements = new List<(string Text, int Start)>();
        var start = 0;
        var i = 0;
        while (i < sql.Length)
        {
            var c = sql[i];
            if (c == '\'' || c == '"')
            {
                // Skip to the closing quote. A doubled quote ('' or "") is an escaped quote,
                // and the loop simply treats it as closing and reopening.
                var close = sql.IndexOf(c, i + 1);
                i = close < 0 ? sql.Length : close + 1;
            }
            else if (c == '-' && i + 1 < sql.Length && sql[i + 1] == '-')
            {
                var lineEnd = sql.IndexOf('\n', i);
                i = lineEnd < 0 ? sql.Length : lineEnd + 1;
            }
            else if (c == '/' && i + 1 < sql.Length && sql[i + 1] == '*')
            {
                var close = sql.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = close < 0 ? sql.Length : close + 2;
            }
            else if (c == ';')
            {
                AddStatement(sql, start, i, statements);
                start = i + 1;
                i++;
            }
            else
            {
                i++;
            }
        }
        AddStatement(sql, start, sql.Length, statements);
        return statements;
    }

    // Adds sql[start..end) as a statement, after skipping the blank lines and -- comment lines
    // in front of it (so Start points at its first real line). Adds nothing if only those remain.
    private static void AddStatement(string sql, int start, int end, List<(string Text, int Start)> statements)
    {
        while (start < end)
        {
            var lineEnd = sql.IndexOf('\n', start, end - start);
            var line = sql[start..(lineEnd < 0 ? end : lineEnd)].Trim();
            if (line.Length > 0 && !line.StartsWith("--"))
            {
                break;
            }
            start = lineEnd < 0 ? end : lineEnd + 1;
        }

        if (start < end)
        {
            statements.Add((sql[start..end], start));
        }
    }

    // One line for the log, e.g. "50 patients, 4 doctors, 120 appointments".
    private static async Task<string> CountRowsAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT (SELECT count(*) FROM patients), (SELECT count(*) FROM doctors),
                   (SELECT count(*) FROM appointments), (SELECT count(*) FROM visits),
                   (SELECT count(*) FROM contact_messages)
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return $"{reader.GetInt64(0)} patients, {reader.GetInt64(1)} doctors, {reader.GetInt64(2)} appointments, " +
               $"{reader.GetInt64(3)} visits, {reader.GetInt64(4)} contact messages";
    }

    // The development accounts the README lists, created only when the users table is empty.
    // Done in C# (not seed.sql) because the password hash must come from PasswordHasher<User>,
    // the same class that checks it at login. Doctors and the demo patient are linked by email:
    // seed.sql gives them the same email as their account.
    private static async Task CreateAccountsIfMissingAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var hasher = new PasswordHasher<User>();
        User NewUser(string fullName, string email, string role, string password)
        {
            var user = new User { FullName = fullName, Email = email, Role = role };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            return user;
        }

        NewUser("Admin User", "admin@hospital.test", "admin", "Admin123!");
        NewUser("Staff User", "staff@hospital.test", "staff", "Staff123!");

        // One account per seeded dentist (dr.dina@hospital.test, ...). Setting the navigation
        // property makes EF fill in doctors.user_id with the new user's id.
        var doctors = await db.Doctors.Where(d => d.UserId == null).ToListAsync();
        foreach (var doctor in doctors)
        {
            doctor.User = NewUser(doctor.FullName, doctor.Email, "doctor", "Doctor123!");
        }

        // The demo patient: the first seeded patient has the email patient@hospital.test.
        var patient = await db.Patients.SingleOrDefaultAsync(p => p.Email == "patient@hospital.test");
        if (patient != null)
        {
            patient.User = NewUser(patient.FullName, patient.Email, "patient", "Patient123!");
        }

        // One SaveChanges = one transaction: all accounts and links are created, or none.
        await db.SaveChangesAsync();
        logger.LogInformation(
            "Created the login accounts: admin@hospital.test, staff@hospital.test, {Doctors} doctor accounts{Patient}.",
            doctors.Count, patient == null ? "" : " and patient@hospital.test");
    }

    // After a reset or first setup. Google Calendar is only a mirror, so nothing here can stop the
    // app from starting: a Google failure is logged, and those appointments stay without an event.
    //   1. doctors.calendar_id for each seeded doctor, from GoogleCalendar:SeedDoctorCalendars (by email);
    //   2. delete the events an EARLIER run created in those calendars (tagged source =
    //      hospital-info-system; anything else in the calendar is never touched);
    //   3. create one event per future booked appointment and store its google_event_id.
    // Step 2 is why a second reset doesn't leave duplicates: the old events are removed before
    // the new ones are created, because the new database no longer knows the old event ids.
    private static async Task SyncSeedCalendarsAsync(AppDbContext db, GoogleCalendarSync calendar, ILogger logger)
    {
        if (!calendar.IsEnabled)
        {
            logger.LogInformation("Google Calendar sync is off, so the seeded doctors' calendars were not set up.");
            return;
        }

        var doctors = await db.Doctors.ToListAsync();
        foreach (var doctor in doctors)
        {
            if (calendar.SeedDoctorCalendars.TryGetValue(doctor.Email, out var calendarId))
            {
                doctor.CalendarId = calendarId;
            }
        }
        await db.SaveChangesAsync();

        var removed = 0;
        var failedCalendars = new List<string>();
        foreach (var doctor in doctors.Where(d => d.CalendarId != null))
        {
            var count = await calendar.ClearAppEventsAsync(doctor.CalendarId!);
            if (count < 0)
            {
                failedCalendars.Add(doctor.CalendarId!); // already logged by GoogleCalendarSync
            }
            else
            {
                removed += count;
            }
        }

        var now = DateTime.UtcNow;
        var appointments = await db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Where(a => a.Status == "booked" && a.VisitDatetime > now && a.Doctor.CalendarId != null)
            .OrderBy(a => a.VisitDatetime)
            .ToListAsync();
        var created = 0;
        foreach (var appointment in appointments)
        {
            // A calendar we couldn't clear still has its old events: adding new ones would duplicate them.
            if (failedCalendars.Contains(appointment.Doctor.CalendarId!))
            {
                continue;
            }
            var eventId = await calendar.CreateEventAsync(appointment.Doctor.CalendarId!, new CalendarAppointment(
                appointment.Id, appointment.PatientId, appointment.Patient.FullName, appointment.AppointmentType,
                appointment.VisitDatetime, appointment.Notes));
            if (eventId != null)
            {
                appointment.GoogleEventId = eventId;
                created++;
            }
        }
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Google Calendar: {Doctors} seeded doctors linked to their calendars; removed {Removed} old app events, created {Created} of {Total} events for future booked appointments.",
            doctors.Count(d => d.CalendarId != null), removed, created, appointments.Count);
    }

    // Used only by the reset: the photos and files belong to patients that no longer exist.
    private static void DeleteUploadedFiles(IWebHostEnvironment env)
    {
        var folders = new[]
        {
            UploadedFiles.PhotosFolder(env.WebRootPath),            // wwwroot/uploads/patients
            UploadedFiles.DoctorPhotosFolder(env.WebRootPath),      // wwwroot/uploads/doctors
            UploadedFiles.PatientFilesFolder(env.ContentRootPath),  // App_Data/patient-files (private)
        };
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            foreach (var file in Directory.GetFiles(folder))
            {
                if (Path.GetFileName(file) != ".gitkeep")
                {
                    File.Delete(file);
                }
            }
        }
    }
}
