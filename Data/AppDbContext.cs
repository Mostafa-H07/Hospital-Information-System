using HospitalInformationSystem.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospitalInformationSystem.Data;

// EF Core only MAPS to the tables created by database/schema.sql.
// There are no migrations: never call EnsureCreated() or Migrate().
// Table and column names come from UseSnakeCaseNamingConvention() in Program.cs
// (FullName -> full_name, Patients -> patients).
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // PostgreSQL's default names for the email UNIQUE constraints in schema.sql.
    public const string UsersEmailUnique = "users_email_key";
    public const string PatientsEmailUnique = "patients_email_key";

    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Only what conventions can't work out. Constraints and lengths live in schema.sql.

        // The database fills these in, so EF must not send its own value on INSERT.
        modelBuilder.Entity<Patient>()
            .Property(p => p.CreatedAt)
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd();

        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasDefaultValue("staff");
    }

    // True when SaveChanges failed because a UNIQUE constraint was broken.
    // Usage:
    //   catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientsEmailUnique))
    //   {
    //       ModelState.AddModelError(nameof(PatientInput.Email), "This email is already registered.");
    //       return View(input);
    //   }
    public static bool IsUniqueViolation(DbUpdateException error, string constraintName)
    {
        return error.InnerException is PostgresException pg
            && pg.SqlState == PostgresErrorCodes.UniqueViolation
            && pg.ConstraintName == constraintName;
    }
}
