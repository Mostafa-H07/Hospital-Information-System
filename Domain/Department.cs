namespace HospitalInformationSystem.Domain;

// Maps to the "departments" table (see database/schema.sql).
public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
