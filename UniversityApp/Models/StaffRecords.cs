using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public record StaffRecordRow(int StaffId, string Name, string Department, string Role);

public class StaffRecordsPage
{
    public string? Search { get; set; }
    public int Page { get; set; }
    public int Total { get; set; }
    public List<StaffRecordRow> Records { get; set; } = new();
}

public class StaffEditForm
{
    public int StaffId { get; set; }
    public string? NationalId { get; set; }
    public string? Department { get; set; }
    public string? Role { get; set; }
    [Range(1, 3)] public int RoleId { get; set; }
    public bool IsInstructor { get; set; }
    [Required] public int? DepartmentId { get; set; }
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<RegistrationOption> Roles { get; set; } = new();
    [Required, StringLength(100)] public string FirstName { get; set; } = "";
    [Required, StringLength(100)] public string LastName { get; set; } = "";
    [Range(1, 2)] public byte? Gender { get; set; }
    [DataType(DataType.Date)] public DateTime? BirthDate { get; set; }
    [Phone, StringLength(15)] public string? Phone { get; set; }
    [Required, DataType(DataType.Date)] public DateTime? HiringDate { get; set; }
    [StringLength(100)] public string? Degree { get; set; }
    [StringLength(100)] public string? Specialization { get; set; }
    public string? ErrorMessage { get; set; }
}
