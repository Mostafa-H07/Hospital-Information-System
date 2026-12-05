namespace HospitalInformationSystem.Domain;

// Maps to the "users" table (see database/schema.sql).
// A staff account that can log in. Never bind a form to this class directly:
// use a model from the Models folder (e.g. LoginInput).
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";

    // Output of PasswordHasher<User>.HashPassword. The plain password is never stored.
    public string PasswordHash { get; set; } = "";

    // "admin" or "staff".
    public string Role { get; set; } = "staff";
}
