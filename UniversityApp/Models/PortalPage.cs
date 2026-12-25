namespace UniversityApp.Models;

public record PortalLink(string Label, string Page);

public class PortalPage
{
    public string Portal { get; init; } = "";
    public string Page { get; init; } = "";
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public PortalLink[] Navigation { get; init; } = [];
    public List<CourseOffering> Catalog { get; set; } = new();
    public SectionTool[] Tools { get; init; } = [];
    public StudentGradesPage? AcademicResults { get; set; }
    public StudentEnrollmentsViewModel? StudentEnrollments { get; set; }
    public InstructorWorkspace? Teaching { get; set; }
    public PortalInformation? Information { get; set; }
    public string? StudentDataError { get; set; }
    public EnrollmentPlanner? Planner { get; set; }
}

public record PortalInformation(string Name, string Identifier, string Department, string? Status);

public static class PortalPages
{
    public static readonly PortalLink[] Student =
    [
        new("Dashboard", "dashboard"), new("My Information", "information"),
        new("My Enrollments", "enrollments"), new("Course Enrollment", "enrollment"),
        new("My Grades", "grades"), new("Academic Transcript", "transcript")
    ];

    public static readonly PortalLink[] Instructor =
    [
        new("Dashboard", "dashboard"), new("My Information", "information"),
        new("My Courses", "courses"), new("Class Rosters", "rosters"),
        new("Teaching Schedule", "schedule"), new("Grade Management", "grades")
    ];

    public static readonly PortalLink[] Admin = [new("Dashboard", "dashboard")];

    public static PortalPage? Create(string portal, string page)
    {
        PortalLink[] navigation = portal switch { "Student" => Student, "Instructor" => Instructor, "Admin" => Admin, _ => [] };
        var link = navigation.FirstOrDefault(item => item.Page == page);
        if (link is null) return null;
        var description = (portal, page) switch
        {
            ("Student", "dashboard") => "Your academic overview, enrollment and results.",
            ("Student", "information") => "Your personal and academic record.",
            ("Student", "enrollments") => "Your enrolled courses and weekly schedule.",
            ("Student", "enrollment") => "Browse course offerings and manage enrollment periods.",
            ("Student", "grades") => "Your course grades and results.",
            ("Student", "transcript") => "Your academic history and completed credits.",
            ("Instructor", "dashboard") => "Your teaching assignments and upcoming classes.",
            ("Instructor", "information") => "Your staff information.",
            ("Instructor", "courses") => "Your assigned course offerings.",
            ("Instructor", "rosters") => "Students enrolled in your classes.",
            ("Instructor", "schedule") => "Your weekly teaching meetings.",
            ("Instructor", "grades") => "Review and record course grades.",
            _ => "University academic management tools."
        };
        return new PortalPage
        {
            Portal = portal, Page = page, Title = link.Label, Description = description,
            Navigation = navigation,
            Tools = portal == "Admin" ? UniversitySections.All[0].Tools : []
        };
    }
}
