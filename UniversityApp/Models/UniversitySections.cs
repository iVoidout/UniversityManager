namespace UniversityApp.Models;

public record SectionTool(string Title, string Description, string? Controller = null, string? Action = null);
public record UniversitySection(string Slug, string Title, string Description, string Icon, SectionTool[] Tools);

public static class UniversitySections
{
    private static readonly SectionTool[] AdministrationTools =
    [
        new("Student registration", "Create a new student record.", "Students", "Register"),
        new("Staff registration", "Create an academic staff record.", "Staff", "Register"),
        new("Staff records", "Find and update academic staff information.", "Staff", "Records"),
        new("Student records", "Find and update student information.", "Students", "Records"),
        new("Semester management", "Manage academic terms and current semesters.")
    ];

    private static readonly SectionTool[] DepartmentTools =
    [
        new("Course offerings", "Browse offerings by semester.", "CourseOfferings", "Index"),
        new("Create course offering", "Assign a course, instructor and semester.", "OfferingPlanning", "Create"),
        new("Course schedules", "Add weekly classes and classroom assignments.", "OfferingPlanning", "Schedule"),
        new("Enrollment windows", "Set enrollment dates and withdrawal deadlines.", "EnrollmentWindows", "Index"),
        new("Curriculum management", "Manage courses assigned to departments.")
    ];

    private static readonly SectionTool[] StudentTools =
    [
        new("Student enrollments", "View schedules, enroll students and process withdrawals.", "StudentEnrollments", "Index"),
        new("Grades and progress", "Review course results and graduation credits.", "StudentGrades", "Index")
    ];

    private static readonly SectionTool[] InstructorTools =
    [
        new("Teaching workspace", "Review teaching assignments, weekly schedules and class rosters, and record grades.", "InstructorWorkspace", "Index"),
        new("Course offerings", "Browse offered courses and their instructors.", "CourseOfferings", "Index")
    ];

    private static SectionTool[] Combine(params SectionTool[][] groups) =>
        groups.SelectMany(group => group).DistinctBy(tool => tool.Title).ToArray();

    public static readonly UniversitySection[] All =
    [
        new("administration", "Administration", "University operations and academic management.", "building",
            Combine(AdministrationTools, DepartmentTools, StudentTools, InstructorTools)),
        new("students", "Students", "Enrollment, schedules and academic results.", "students", StudentTools),
        new("instructors", "Instructors", "Teaching schedules, class rosters and grades.", "book", InstructorTools),
        new("departments", "Department Head", "Department planning and academic management.", "layers",
            Combine(DepartmentTools, StudentTools, InstructorTools, AdministrationTools))
    ];
}
