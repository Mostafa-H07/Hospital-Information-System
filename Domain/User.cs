namespace HospitalInformationSystem.Domain;

// Maps to the "users" table (see database/schema.sql).
// Everyone who can log in. Never bind a form to this class directly:
// use a model from the Models folder (e.g. LoginInput, RegisterInput).
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";

    // Output of PasswordHasher<User>.HashPassword. The plain password is never stored.
    public string PasswordHash { get; set; } = "";

    // "admin", "staff", "doctor" or "patient" (schema.sql has a CHECK).
    public string Role { get; set; } = "staff";
}
