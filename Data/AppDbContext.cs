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
    public const string DoctorsEmailUnique = "doctors_email_key";

    // The partial unique indexes that prevent double booking (schema.sql), and the
    // UNIQUE on visits.appointment_id (one visit per appointment).
    public const string DoctorSlotUnique = "ux_appointments_doctor_slot";
    public const string PatientSlotUnique = "ux_appointments_patient_slot";
    public const string VisitsAppointmentUnique = "visits_appointment_id_key";

    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<PatientFile> PatientFiles => Set<PatientFile>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Only what conventions can't work out. Constraints and lengths live in schema.sql.

        // The database fills these in (DEFAULT now()), so EF must not send its own value on INSERT.
        modelBuilder.Entity<Patient>().Property(p => p.CreatedAt).HasDefaultValueSql("now()");
        modelBuilder.Entity<Appointment>().Property(a => a.CreatedAt).HasDefaultValueSql("now()");
        modelBuilder.Entity<Visit>().Property(v => v.CreatedAt).HasDefaultValueSql("now()");
        modelBuilder.Entity<PatientFile>().Property(f => f.UploadedAt).HasDefaultValueSql("now()");
        modelBuilder.Entity<ContactMessage>().Property(m => m.CreatedAt).HasDefaultValueSql("now()");

        // EF guesses CASCADE for a required foreign key, but schema.sql says RESTRICT for doctors
        // (a doctor with appointments or visits can't be deleted). Tell EF the same thing.
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Doctor).WithMany()
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Doctor).WithMany()
            .OnDelete(DeleteBehavior.Restrict);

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
