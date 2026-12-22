namespace UniversityApp.Models;

public class StudentEnrollment
{
    public string Course { get; set; } = "";
    public int Credits { get; set; }
    public string Instructor { get; set; } = "";
    public string Day { get; set; } = "";
    public string StartingTime { get; set; } = "";
    public string EndingTime { get; set; } = "";
    public string Floor { get; set; } = "";
    public string Classroom { get; set; } = "";
    public DateTime? ExamDate { get; set; }
    public string OfferingId { get; set; } = "";
}