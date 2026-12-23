using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public class EnrollmentWindow
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = "";
    public string SemesterId { get; set; } = "";
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public DateTime WithdrawalUtc { get; set; }
    public string Status => DateTime.UtcNow < StartUtc ? "Upcoming" :
        DateTime.UtcNow < EndUtc ? "Open" : "Closed";
}

public class EnrollmentWindowPage
{
    [Required, Display(Name = "Department")]
    public int? DepartmentId { get; set; }
    [Required, StringLength(4, MinimumLength = 4), Display(Name = "Semester")]
    public string? SemesterId { get; set; }
    [Required, Display(Name = "Enrollment start (UTC)")]
    public DateTime? StartUtc { get; set; }
    [Required, Display(Name = "Enrollment end (UTC)")]
    public DateTime? EndUtc { get; set; }
    [Required, Display(Name = "Withdrawal deadline (UTC)")]
    public DateTime? WithdrawalUtc { get; set; }
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<Semester> Semesters { get; set; } = new();
    public List<EnrollmentWindow> Windows { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
