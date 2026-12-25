namespace UniversityApp.Models;

public class StaffAccountViewModel
{
    public int StaffId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string NationalId { get; set; } = "";
    public string Department { get; set; } = "";
    public string StaffRole { get; set; } = "";

    public bool IsInstructor { get; set; }

    public bool HasAccount { get; set; }
    public bool HasAdminRole { get; set; }
    public bool HasInstructorRole { get; set; }
    public bool IsLockedOut { get; set; }
}