using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalInformationSystem.Data;

// Runs once when the app starts (called from Program.cs) and makes sure the database is ready:
//   1. the database exists,
//   2. the tables and sample data exist (created from database/schema.sql and database/seed.sql),
//   3. the two login accounts exist.
// The SQL scripts stay the single source of truth for the schema: this class only runs them.
// There are no EF Core migrations.
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(AppDbContext db, IWebHostEnvironment env, ILogger logger, bool resetDatabase)
    {
        var connectionString = db.Database.GetConnectionString()!;

        try
        {
            // Step 1: create the database itself if it doesn't exist yet.
            await CreateDatabaseIfMissingAsync(connectionString, logger);

            // Step 2: create the tables and sample data if they are missing (or if a reset was asked for).
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            if (resetDatabase)
            {
                if (!await RunScriptsAsync(connection, env, logger))
                {
                    return;
                }
                DeleteUploadedPhotos(env);
                logger.LogWarning("Database reset: all tables were recreated from schema.sql and seed.sql, and uploaded photos were deleted.");
            }
            else if (!await TablesExistAsync(connection))
            {
                // Only when the tables are missing: schema.sql starts with DROP TABLE,
                // so running it on a database that has tables would delete all the data.
                if (!await RunScriptsAsync(connection, env, logger))
                {
                    return;
                }
                logger.LogInformation("Created the tables and sample data from schema.sql and seed.sql.");
            }

            // Step 3: create the login accounts if the users table is empty.
            await CreateStaffAccountsIfMissingAsync(db, logger);
        }
        catch (NpgsqlException ex)
        {
            // Wrong password, PostgreSQL not running, ... : one clear line instead of a stack trace.
            logger.LogError(
                "Could not connect to the database ({Message}). Check ConnectionStrings:HospitalDb in appsettings.Development.json and that PostgreSQL is running.",
                ex.Message);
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
    // undoes all of it, so the database is never left half-created.
    // Returns false (after logging which file failed) if a script has an error.
    private static async Task<bool> RunScriptsAsync(NpgsqlConnection connection, IWebHostEnvironment env, ILogger logger)
    {
        await using var transaction = await connection.BeginTransactionAsync();

        foreach (var fileName in new[] { "schema.sql", "seed.sql" })
        {
            var path = Path.Combine(env.ContentRootPath, "database", fileName);
            var sql = await File.ReadAllTextAsync(path);

            try
            {
                await using var command = new NpgsqlCommand(sql, connection, transaction);
                await command.ExecuteNonQueryAsync();
            }
            catch (PostgresException ex)
            {
                // Leaving without Commit rolls the transaction back.
                logger.LogError("database/{File} failed ({Message}). Nothing was changed. Fix the script and run the app again.", fileName, ex.MessageText);
                return false;
            }
        }

        await transaction.CommitAsync();
        return true;
    }

    // The same two accounts the README lists. Done in C# (not seed.sql) because the password
    // hash must come from PasswordHasher<User>, the same class that checks it at login.
    private static async Task CreateStaffAccountsIfMissingAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var hasher = new PasswordHasher<User>();
        var admin = new User { FullName = "Admin User", Email = "admin@hospital.test", Role = "admin" };
        var staff = new User { FullName = "Staff User", Email = "staff@hospital.test", Role = "staff" };
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
        staff.PasswordHash = hasher.HashPassword(staff, "Staff123!");

        db.Users.AddRange(admin, staff);
        await db.SaveChangesAsync();
        logger.LogInformation("Created the login accounts admin@hospital.test and staff@hospital.test.");
    }

    // Used only by the reset: the photos belong to patients that no longer exist.
    private static void DeleteUploadedPhotos(IWebHostEnvironment env)
    {
        var folder = Path.Combine(env.WebRootPath, "uploads", "patients");
        if (!Directory.Exists(folder))
        {
            return;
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
