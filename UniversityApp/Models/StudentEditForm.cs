using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public class StudentEditForm
{
    [Required, StringLength(10, MinimumLength = 10)]
    public string StudentId { get; set; } = "";
    public string? NationalId { get; set; }
    [Required, StringLength(100)] public string FirstName { get; set; } = "";
    [Required, StringLength(100)] public string LastName { get; set; } = "";
    [Range(1, 2)] public byte? Gender { get; set; }
    [DataType(DataType.Date)] public DateTime? BirthDate { get; set; }
    [StringLength(20), Phone] public string? Phone { get; set; }
    [Required] public int? DepartmentId { get; set; }
    [Required, StringLength(4, MinimumLength = 4)] public string? EntrySemesterId { get; set; }
    [Required] public int? StatusId { get; set; }
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<RegistrationOption> Statuses { get; set; } = new();
    public List<Semester> Semesters { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
