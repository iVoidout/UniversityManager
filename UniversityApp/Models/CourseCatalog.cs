using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public record CourseRecord(int Id, string Title, int Credits, string Type, string Department);
public record PrerequisiteOption(int Id, string Title, int TypeId, int DepartmentId);
public record CurriculumCourse(int Id, string Title, int Credits, string Type, bool Assigned);

public class CurriculumPage
{
    public int? DepartmentId { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; }
    public int Total { get; set; }
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<CurriculumCourse> Courses { get; set; } = new();
}

public class CourseCatalogPage
{
    public string? Search { get; set; }
    public int Page { get; set; }
    public int Total { get; set; }
    public List<CourseRecord> Courses { get; set; } = new();
}

public class CourseEditForm
{
    public int? CourseId { get; set; }
    [Required, StringLength(150), Display(Name = "Course title")]
    public string Title { get; set; } = "";
    [Range(1, 255), Display(Name = "Credits")]
    public int Credits { get; set; }
    [Required, Display(Name = "Course type")]
    public int? TypeId { get; set; }
    [Required, Display(Name = "Department")]
    public int? DepartmentId { get; set; }
    public List<RegistrationOption> Types { get; set; } = new();
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<int> PrerequisiteIds { get; set; } = new();
    public List<PrerequisiteOption> PrerequisiteOptions { get; set; } = new();
}
