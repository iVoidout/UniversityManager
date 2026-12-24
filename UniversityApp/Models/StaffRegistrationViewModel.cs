using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public class StaffRegistrationViewModel
{
    [Required, StringLength(100), Display(Name = "First name")]
    public string FirstName { get; set; } = "";
    [Required, StringLength(100), Display(Name = "Last name")]
    public string LastName { get; set; } = "";
    [Required, StringLength(10, MinimumLength = 10), Display(Name = "National ID")]
    public string NationalId { get; set; } = "";
    [Range(1, 2)] public byte? Gender { get; set; }
    [DataType(DataType.Date), Display(Name = "Birth date")]
    public DateTime? BirthDate { get; set; }
    [StringLength(15), Phone] public string? Phone { get; set; }
    [Required, Display(Name = "Department")] public int? DepartmentId { get; set; }
    [Required, Display(Name = "Staff role")] public int? RoleId { get; set; }
    [Required, DataType(DataType.Date), Display(Name = "Hiring date")]
    public DateTime? HiringDate { get; set; }
    [StringLength(100)] public string? Degree { get; set; }
    [StringLength(100)] public string? Specialization { get; set; }
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<RegistrationOption> Roles { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
