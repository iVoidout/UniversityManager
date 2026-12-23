namespace UniversityApp.Models;

public record SectionTool(string Title, string Description, string? Controller = null, string? Action = null);
public record UniversitySection(string Slug, string Title, string Description, string Icon, SectionTool[] Tools);

public static class UniversitySections
{
    public static readonly UniversitySection[] All =
    [
        new("administration", "Administration", "University records and administrative operations.", "building",
        [
            new("Student registration", "Create a new student record.", "Students", "Register"),
            new("Semester management", "Manage academic terms and current semesters.")
        ]),
        new("students", "Students", "Enrollment, schedules and student academic records.", "students",
        [
            new("Student enrollments", "View schedules, enroll students and process withdrawals.", "StudentEnrollments", "Index"),
            new("Grades and GPA", "Review student academic results.")
        ]),
        new("instructors", "Instructors", "Teaching schedules, class rosters and grades.", "book",
        [
            new("Course offerings", "Browse offered courses and their instructors.", "CourseOfferings", "Index"),
            new("Class rosters", "View students in each teaching group."),
            new("Grade entry", "Record grades for enrolled students.")
        ]),
        new("departments", "Departments", "Curriculum planning and course offerings.", "layers",
        [
            new("Course offerings", "Browse offerings by semester.", "CourseOfferings", "Index"),
            new("Create course offering", "Assign a course, instructor and semester.", "OfferingPlanning", "Create"),
            new("Course schedules", "Add weekly classes and classroom assignments.", "OfferingPlanning", "Schedule"),
            new("Enrollment windows", "Set enrollment dates and withdrawal deadlines for each department.", "EnrollmentWindows", "Index"),
            new("Curriculum management", "Manage courses assigned to departments.")
        ])
    ];
}
