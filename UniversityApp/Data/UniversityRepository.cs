
using Microsoft.Data.SqlClient;
using System.Data;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    private readonly string _connectionString;

    public UniversityRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("UniversityDB")
            ?? throw new InvalidOperationException(
                "UniversityDB connection string is missing.");
    }

    public async Task<List<RegistrationOption>> GetDepartmentsAsync()
    {
        return await GetRegistrationOptionsAsync(
            "SELECT department_id, department_name FROM Departments ORDER BY department_name");
    }

    public async Task<List<RegistrationOption>> GetStudentStatusesAsync()
    {
        return await GetRegistrationOptionsAsync(
            "SELECT status_id, status_title FROM Student_Status ORDER BY status_id");
    }

    private async Task<List<RegistrationOption>> GetRegistrationOptionsAsync(string query)
    {
        var options = new List<RegistrationOption>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            options.Add(new RegistrationOption
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }
        return options;
    }

    public async Task<string> RegisterStudentAsync(StudentRegistrationViewModel student)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("pr_Student_Register", connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add("@first_name", SqlDbType.VarChar, 100).Value = student.FirstName.Trim();
        command.Parameters.Add("@last_name", SqlDbType.VarChar, 100).Value = student.LastName.Trim();
        command.Parameters.Add("@national_id", SqlDbType.Char, 10).Value = student.NationalId.Trim();
        command.Parameters.Add("@gender", SqlDbType.TinyInt).Value = (object?)student.Gender ?? DBNull.Value;
        command.Parameters.Add("@birth_date", SqlDbType.Date).Value = (object?)student.BirthDate ?? DBNull.Value;
        command.Parameters.Add("@phone", SqlDbType.VarChar, 15).Value =
            string.IsNullOrWhiteSpace(student.Phone) ? DBNull.Value : student.Phone.Trim();
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = student.DepartmentId!.Value;
        command.Parameters.Add("@status_id", SqlDbType.Int).Value = student.StatusId!.Value;
        command.Parameters.Add("@entry_semester_id", SqlDbType.Char, 4).Value = student.EntrySemesterId!;

        var studentIdParameter = command.Parameters.Add("@student_id", SqlDbType.Char, 10);
        studentIdParameter.Direction = ParameterDirection.Output;

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();

        return studentIdParameter.Value.ToString()!.Trim();
    }

    // ==========================================
    // SEMESTERS
    // ==========================================

    public async Task<List<Semester>> GetSemestersAsync()
    {
        var semesters = new List<Semester>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "pr_Semesters_Show", connection);

        command.CommandType = CommandType.StoredProcedure;

        await connection.OpenAsync();

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            semesters.Add(new Semester
            {
                SemesterId = reader["semester_id"].ToString() ?? "",
                StartDate = Convert.ToDateTime(reader["start_date"]),
                EndDate = Convert.ToDateTime(reader["end_date"]),
                IsCurrent = Convert.ToBoolean(reader["is_current"])
            });
        }

        return semesters;
    }

    // ==========================================
    // COURSE OFFERINGS
    // ==========================================

    public async Task<List<CourseOffering>> GetAllAsync(
        string? semesterId = null)
    {
        var offerings = new List<CourseOffering>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "pr_CourseOfferings_Show", connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value =
            string.IsNullOrWhiteSpace(semesterId)
                ? DBNull.Value
                : semesterId;

        await connection.OpenAsync();

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            offerings.Add(new CourseOffering
            {
                Semester = reader["Semester"].ToString() ?? "",
                Course = reader["Course"].ToString() ?? "",
                Credits = Convert.ToInt32(reader["Credits"]),
                Instructor = reader["Instructor"].ToString() ?? "",
                OfferingId = reader["Offering ID"].ToString() ?? "",
                ExamDate = reader["Exam Date"] == DBNull.Value
                    ? null
                    : Convert.ToDateTime(reader["Exam Date"]),
                Capacity = Convert.ToInt32(reader["Capacity"])
            });
        }

        return offerings;
    }

    // ==========================================
    // STUDENT ENROLLMENTS
    // ==========================================

    public Task EnrollStudentAsync(string studentId, string offeringId) =>
        ChangeEnrollmentAsync("pr_Enrollments_Add", studentId, offeringId);

    public Task WithdrawStudentAsync(string studentId, string offeringId) =>
        ChangeEnrollmentAsync("pr_Enrollments_Remove", studentId, offeringId);

    private async Task ChangeEnrollmentAsync(string procedure, string studentId, string offeringId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(procedure, connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value = studentId;
        command.Parameters.Add("@offering_id", SqlDbType.Char, 11).Value = offeringId;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<StudentEnrollment>> GetStudentEnrollmentsAsync(
        string studentId,
        string? semesterId = null)
    {
        var enrollments = new List<StudentEnrollment>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "pr_Students_Enrollments", connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value =
            studentId;

        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value =
            string.IsNullOrWhiteSpace(semesterId)
                ? DBNull.Value
                : semesterId;

        await connection.OpenAsync();

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            enrollments.Add(new StudentEnrollment
            {
                Course = reader["Course"].ToString() ?? "",
                Credits = Convert.ToInt32(reader["Credits"]),
                Instructor = reader["Instructor"].ToString() ?? "",
                Day = reader["Day"].ToString() ?? "",
                StartingTime = reader["Starting Time"].ToString() ?? "",
                EndingTime = reader["Ending Time"].ToString() ?? "",
                Floor = reader["Floor"].ToString() ?? "",
                Classroom = reader["Classroom"].ToString() ?? "",
                ExamDate = reader["Exam Date"] == DBNull.Value
                    ? null
                    : Convert.ToDateTime(reader["Exam Date"]),
                OfferingId = reader["Offering ID"].ToString() ?? ""
            });
        }

        return enrollments;
    }
    public async Task<string?> GetStudentNationalIdAsync(string studentId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "SELECT RTRIM(national_id) FROM Students WHERE student_id = @student_id",
            connection);

        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value =
            studentId.Trim();

        await connection.OpenAsync();

        var result = await command.ExecuteScalarAsync();

        return result == null || result == DBNull.Value
            ? null
            : result.ToString()?.Trim();
    }
    public async Task<(List<StudentAccountViewModel> Students, int Total, int Page)> GetStudentAccountsAsync(
        string? search, int page, bool newestFirst = false)
    {
        var students = new List<StudentAccountViewModel>();

        const string query = """
            SELECT
                s.student_id,
                s.first_name,
                s.last_name,
                RTRIM(s.national_id) AS national_id
            FROM Students s
            WHERE @search IS NULL OR CHARINDEX(@search, s.student_id) > 0
               OR CHARINDEX(@search, s.national_id) > 0
            ORDER BY CASE WHEN @newest_first = 1 THEN s.student_id END DESC, s.student_id
            OFFSET @offset ROWS FETCH NEXT 25 ROWS ONLY;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var countCommand = new SqlCommand("""
            SELECT COUNT(*) FROM Students s
            WHERE @search IS NULL OR CHARINDEX(@search, s.student_id) > 0
               OR CHARINDEX(@search, s.national_id) > 0
            """, connection);
        countCommand.Parameters.Add("@search", SqlDbType.VarChar, 10).Value =
            (object?)search ?? DBNull.Value;
        await connection.OpenAsync();
        int total = Convert.ToInt32(await countCommand.ExecuteScalarAsync());
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / 25.0)));
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@newest_first", SqlDbType.Bit).Value = newestFirst;
        command.Parameters.Add("@search", SqlDbType.VarChar, 10).Value = (object?)search ?? DBNull.Value;
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (page - 1) * 25;
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            students.Add(new StudentAccountViewModel
            {
                StudentId = reader["student_id"].ToString()!.Trim(),
                FirstName = reader["first_name"].ToString()!,
                LastName = reader["last_name"].ToString()!,
                NationalId = reader["national_id"].ToString()!
            });
        }

        return (students, total, page);
    }
}
