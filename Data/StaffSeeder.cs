using HospitalInformationSystem.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalInformationSystem.Data;

// Creates the two login accounts the first time the app starts.
// This is done in C# (not seed.sql) because the password hash must be
// produced by PasswordHasher<User>, the same class that checks it at login.
public static class StaffSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        // The first check uses the plain database connection instead of an EF query.
        // If the setup is wrong, EF Core would log a long stack trace on its own;
        // this way the team sees one clear line telling them what to do.
        var connection = db.Database.GetDbConnection();
        try
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT count(*) FROM users";
            var userCount = (long)(await command.ExecuteScalarAsync())!;
            if (userCount > 0)
            {
                return;
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            // 42P01: the scripts haven't been run on this database yet.
            logger.LogError("Database tables not found. Run database/schema.sql (and optionally database/seed.sql) first.");
            return;
        }
        catch (NpgsqlException ex)
        {
            // Wrong password, database doesn't exist, PostgreSQL not running, ...
            logger.LogError(
                "Could not connect to the database: {Message} Check ConnectionStrings:HospitalDb in appsettings.Development.json and that PostgreSQL is running.",
                ex.Message);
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
}
