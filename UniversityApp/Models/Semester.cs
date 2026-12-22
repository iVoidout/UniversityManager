namespace UniversityApp.Models;

public class Semester
{
    public string SemesterId { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsCurrent { get; set; }
}