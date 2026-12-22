
using Microsoft.Data.SqlClient;
using System.Data;
using UniversityApp.Models;

namespace UniversityApp.Data;

public class CourseOfferingRepository
{
    private readonly string _connectionString;

    public CourseOfferingRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("UniversityDB")
            ?? throw new InvalidOperationException(
                "UniversityDB connection string is missing.");
    }

    
    public async Task<List<CourseOffering>> GetAllAsync(string? semesterId = null)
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

}
