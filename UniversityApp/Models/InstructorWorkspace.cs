using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public record InstructorOffering(string Id, string Course, string Semester);
public record RosterStudent(int EnrollmentId, string StudentId, string Name, decimal? Grade);
public record TeachingMeeting(string Course, string OfferingId, ScheduleEntry Meeting);

public class InstructorWorkspace
{
    public int? InstructorId { get; set; }
    public string? SemesterId { get; set; }
    public string? OfferingId { get; set; }
    public List<RegistrationOption> Instructors { get; set; } = new();
    public List<Semester> Semesters { get; set; } = new();
    public List<InstructorOffering> Offerings { get; set; } = new();
    public List<ScheduleEntry> Meetings { get; set; } = new();
    public List<TeachingMeeting> TeachingSchedule { get; set; } = new();
    public List<RosterStudent> Roster { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

public class GradeForm
{
    [Required] public int? EnrollmentId { get; set; }
    [Required, Range(0, 20)] public decimal? Grade { get; set; }
    public int? InstructorId { get; set; }
    public string? SemesterId { get; set; }
    [Required, StringLength(11, MinimumLength = 11)] public string? OfferingId { get; set; }
}
