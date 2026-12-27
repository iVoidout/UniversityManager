namespace UniversityApp.Models;

public record SectionTool(string Title, string Description, string? Controller = null, string? Action = null);
public record UniversitySection(string Slug, string Title, string Description, string Icon, SectionTool[] Tools);
public record AdminArea(string Slug, string Title, string Description, string Icon, SectionTool[] Tools);

public static class AdminAreas
{
    public static readonly AdminArea[] All =
    [
        new("departments", "Department management", "Maintain departments and graduation requirements.", "building",
        [
            new("Manage departments", "View and edit departments and graduation credits.", "AdminPortal", "Departments")
        ]),
        new("logs", "Database activity", "Review recorded changes to university records.", "layers",
        [
            new("Log review", "Search recent database changes.", "AdminPortal", "Logs")
        ]),
        new("calendar", "Semester management", "Plan academic terms and select the current semester.", "layers",
        [
            new("Manage semesters", "Create semesters, edit dates and set the current semester.", "AdminPortal", "Semesters")
        ]),
        new("students", "Students", "Register students, maintain records and manage student accounts.", "students",
        [
            new("Student records", "Find and update student records.", "Students", "Records"),
            new("Register student", "Create a student record.", "Students", "Register"),
            new("Student accounts", "Manage student accounts.", "StudentAccounts", "Index")
        ]),
        new("staff", "Staff and teaching", "Maintain staff records and review teaching assignments.", "building",
        [
            new("Staff records", "Find and update academic staff.", "Staff", "Records"),
            new("Staff accounts", "Browse instructors and department heads.", "Staff", "Directory"),
            new("Register staff", "Create an academic staff record.", "Staff", "Register"),
            new("Teaching workspace", "Review teaching assignments and grades.", "InstructorWorkspace", "Index")
        ]),
        new("courses", "Course offerings", "Browse offerings, create groups and schedule classes.", "book",
        [
            new("Manage offerings", "Browse and create course offerings.", "CourseOfferings", "Index"),
            new("Course schedules", "Manage weekly class times and rooms.", "OfferingPlanning", "Schedule")
        ]),
        new("catalog", "Course catalog", "View, create and update the university's courses.", "layers",
        [
            new("Manage courses", "Search the catalog, edit courses or add a new course.", "AdminPortal", "Courses"),
            new("Curriculum management", "Assign courses to department curricula.", "AdminPortal", "Curriculum"),
            new("Department curricula", "View the current courses for each department.", "AdminPortal", "DepartmentCurriculum")
        ]),
        new("enrollment", "Enrollment and results", "Manage enrollment periods, student enrollments and results.", "layers",
        [
            new("Enrollment windows", "Set enrollment dates.", "EnrollmentWindows", "Index"),
            new("Student enrollments", "Review and change enrollments.", "StudentEnrollments", "Index"),
            new("Grades and progress", "Review academic results and credits.", "StudentGrades", "Index")
        ])
    ];
}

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
        new("Enrollment windows", "Set enrollment dates.", "EnrollmentWindows", "Index"),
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
