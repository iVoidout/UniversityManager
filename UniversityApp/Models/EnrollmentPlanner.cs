namespace UniversityApp.Models;

public record PlannerMeeting(int Day, int Start, int End);
public record PlannerEnrollmentResult(string OfferingId, bool Success, string Message);

public class PlannerOffering
{
    public int CourseId { get; set; }
    public string Course { get; set; } = "";
    public string OfferingId { get; set; } = "";
    public int Group { get; set; }
    public string Instructor { get; set; } = "";
    public int Credits { get; set; }
    public int Remaining { get; set; }
    public bool Enrolled { get; set; }
    public bool InDepartment { get; set; }
    public bool Available { get; set; }
    public List<PlannerMeeting> Meetings { get; set; } = new();
}

public class EnrollmentPlanner
{
    // Matches the semester credit limit enforced by the enrollment procedure.
    public int CreditLimit => 20;
    public string? SemesterId { get; set; }
    public EnrollmentWindow? Window { get; set; }
    public bool IsOpen => Window?.Status == "Open";
    public List<PlannerOffering> Offerings { get; set; } = new();
}
