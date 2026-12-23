namespace UniversityApp.Models;

public record StudentGrade(string Course, int Credits, string Semester, string CourseType,
    int Attempt, decimal? Grade, string Result);
public record GraduationProgress(int Earned, int? Required, int? Remaining, string Status);

public class StudentGradesPage
{
    public string? StudentId { get; set; }
    public List<StudentGrade> Grades { get; set; } = new();
    public GraduationProgress? Progress { get; set; }
    public string? ErrorMessage { get; set; }
}
