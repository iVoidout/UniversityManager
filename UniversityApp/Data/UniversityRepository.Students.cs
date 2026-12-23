using Microsoft.Data.SqlClient;
using System.Data;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<PortalInformation?> GetStudentInformationAsync(
        string studentId)
    {
        const string query = """
            SELECT
                CONCAT(s.first_name, ' ', s.last_name) AS full_name,
                s.student_id,
                d.department_name,
                ss.status_title
            FROM Students s
            INNER JOIN Departments d
                ON d.department_id = s.department_id
            INNER JOIN Student_Status ss
                ON ss.status_id = s.status_id
            WHERE s.student_id = @student_id;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);

        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value =
            studentId;

        await connection.OpenAsync();

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new PortalInformation(
            reader["full_name"].ToString() ?? "",
            reader["student_id"].ToString()?.Trim() ?? "",
            reader["department_name"].ToString() ?? "",
            reader["status_title"].ToString()
        );
    }
}