using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public class OfferingForm
{
    [Required] public int? CourseId { get; set; }
    [Required] public int? StaffId { get; set; }
    [Required, StringLength(4, MinimumLength = 4)] public string? SemesterId { get; set; }
    [Required, Range(1, int.MaxValue)] public int? Capacity { get; set; } = 30;
    [DataType(DataType.Date)] public DateTime? ExamDate { get; set; }
    public List<RegistrationOption> Courses { get; set; } = new();
    public List<RegistrationOption> Instructors { get; set; } = new();
    public List<Semester> Semesters { get; set; } = new();
}

public class ScheduleForm
{
    [Required, StringLength(11, MinimumLength = 11)] public string? OfferingId { get; set; }
    [Required, Range(1, 7)] public byte? Day { get; set; }
    [Required] public TimeSpan? StartTime { get; set; }
    [Required] public TimeSpan? EndTime { get; set; }
    [Required] public int? RoomId { get; set; }
    public List<CourseOffering> Offerings { get; set; } = new();
    public List<RegistrationOption> Rooms { get; set; } = new();
    public List<ScheduleEntry> Entries { get; set; } = new();
}

public record ScheduleEntry(string Day, TimeSpan Start, TimeSpan End, string Room);
