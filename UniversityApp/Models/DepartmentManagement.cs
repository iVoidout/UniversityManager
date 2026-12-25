using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public record DepartmentRecord(int Id, string Name, int? RequiredCredits, string? Head);
public record DepartmentHeadOption(int Id, string Name, bool IsInstructor);

public class DepartmentManagementPage
{
    public string? Search { get; set; }
    public int Page { get; set; }
    public int Total { get; set; }
    public List<DepartmentRecord> Departments { get; set; } = new();
}

public class DepartmentForm
{
    public int? DepartmentId { get; set; }
    [Required, StringLength(100), Display(Name = "Department name")]
    public string Name { get; set; } = "";
    [Range(1, int.MaxValue), Display(Name = "Required graduation credits")]
    public int? RequiredCredits { get; set; }
    [Display(Name = "Department head")]
    public int? HeadId { get; set; }
    [Display(Name = "Previous head's academic role")]
    public int? PreviousHeadRoleId { get; set; }
    public int? CurrentHeadId { get; set; }
    public bool CurrentHeadIsInstructor { get; set; }
    public List<DepartmentHeadOption> HeadOptions { get; set; } = new();
    public List<RegistrationOption> PreviousHeadRoles { get; set; } = new();
}
