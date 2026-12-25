using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public record SemesterRecord(string Id, string Type, DateTime Start, DateTime End, bool IsCurrent);

public class SemesterManagementPage
{
    public List<SemesterRecord> Semesters { get; set; } = new();
}

public class SemesterForm
{
    public bool IsNew { get; set; }
    [Required, StringLength(4, MinimumLength = 4), Display(Name = "Semester ID")]
    public string SemesterId { get; set; } = "";
    [Required, Display(Name = "Semester type")]
    public int? TypeId { get; set; }
    [Required, DataType(DataType.Date), Display(Name = "Start date")]
    public DateTime? StartDate { get; set; }
    [Required, DataType(DataType.Date), Display(Name = "End date")]
    public DateTime? EndDate { get; set; }
    public List<RegistrationOption> Types { get; set; } = new();
}
