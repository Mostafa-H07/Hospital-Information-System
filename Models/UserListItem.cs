namespace HospitalInformationSystem.Models;

// One row of the admin's user list (/Users).
public class UserListItem
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";

    // The patient or doctor record this account is linked to (patients.user_id / doctors.user_id), if any.
    public string? LinkedPatient { get; set; }
    public string? LinkedDoctor { get; set; }
}
