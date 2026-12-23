namespace UniversityApp.Models;

public class StudentEnrollmentsViewModel
{
    public string StudentId { get; set; } = "";
    public string SelectedSemesterId { get; set; } = "";

    public List<Semester> Semesters { get; set; } = new();
    public List<StudentEnrollment> Enrollments { get; set; } = new();
    public List<CourseOffering> Offerings { get; set; } = new();
    public EnrollmentWindow? Window { get; set; }

    public string? ErrorMessage { get; set; }
}
