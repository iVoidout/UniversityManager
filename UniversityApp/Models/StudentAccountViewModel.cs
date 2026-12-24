namespace UniversityApp.Models;

public class StudentAccountViewModel
{
    public string StudentId { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string NationalId { get; set; } = "";
    public bool HasAccount { get; set; }
    public bool HasStudentRole { get; set; }
    public bool IsLockedOut { get; set; }
}