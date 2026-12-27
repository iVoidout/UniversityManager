# University Management System

A web application for managing university academic and administrative processes.

## Features
- Role-based login (Admin, Instructor, Student)
- Student and staff records and accounts
- Departments, semesters, courses, prerequisites and curricula
- Course offerings and weekly class schedules
- Course enrollment with capacity, prerequisite, credit-limit and time-conflict checks
- Grade entry and student transcripts

## Technologies
C#, ASP.NET Core MVC (.NET 10), ASP.NET Core Identity, Entity Framework Core, SQL Server, Razor, Bootstrap

# Screenshots

### Student Portal

<table align="center">
  <tr>
    <td align="center"><img src="Documentation/Design/StudentPortal.png" width="440" alt="Student portal dashboard"></td>
    <td align="center"><img src="Documentation/Design/Enrollments.png" width="440" alt="Student enrollment planner"></td>
  </tr>
  <tr>
    <td align="center"><img src="Documentation/Design/Enrollments_Choices.png" width="440" alt="Available enrollment choices"></td>
    <td align="center"><img src="Documentation/Design/Enrollments_Alternative.png" width="440" alt="Alternative course offerings"></td>
  </tr>
</table>

### Admin Portal

<table align="center">
  <tr>
    <td align="center"><img src="Documentation/Design/AdminPortal.png" width="440" alt="Admin portal dashboard"></td>
    <td align="center"><img src="Documentation/Design/Log_Review.png" width="440" alt="Admin log review"></td>
  </tr>
  <tr>
    <td align="center"><img src="Documentation/Design/StudentAccounts.png" width="440" alt="Student account management"></td>
    <td align="center"><img src="Documentation/Design/Enrollment_Window.png" width="440" alt="Enrollment window management"></td>
  </tr>
</table>

# Setup
1. Install the .NET 10 SDK and SQL Server.
2. Run the scripts in `UniversityApp/SQL Database/`, starting with the database and tables script.
3. In `UniversityApp/appsettings.json`, set both connection strings (`UniversityDB`, `UniversityAuth`) to your server.
4. Apply the Identity migrations: `dotnet ef database update --project UniversityApp`
5. Run: `dotnet run --project UniversityApp`

## Repository layout
```
UniversityApp/     source code
docs/              SRS and architecture documents
docs/diagrams/     draw.io files
docs/design/       screenshots and design files
README.md
```
