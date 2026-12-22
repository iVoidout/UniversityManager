namespace UniversityApp.Models;

public class CourseOffering
{
    public string Semester { get; set; } = "";
    public string Course { get; set; } = "";
    public int Credits { get; set; }
    public string Instructor { get; set; } = "";
    public string OfferingId { get; set; } = "";
    public DateTime? ExamDate { get; set; }
    public int Capacity { get; set; }
}