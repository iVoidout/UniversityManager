
using Microsoft.Data.SqlClient;
using System.Data;
using UniversityApp.Models;

namespace UniversityApp.Data;

public class UniversityRepository
{
    private readonly string _connectionString;

    public UniversityRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("UniversityDB")
            ?? throw new InvalidOperationException(
                "UniversityDB connection string is missing.");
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
}
