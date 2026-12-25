using Microsoft.Data.SqlClient;
using System.Data;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<List<CourseOffering>> GetStudentCourseOfferingsAsync(string studentId, string semesterId)
    {
        const string query = """
            SELECT co.semester_id, c.course_title, c.credits,
                   CONCAT(st.first_name, ' ', st.last_name), co.offering_id, co.exam_date, co.capacity
            FROM Students s
            INNER JOIN Department_Curriculum dc ON dc.department_id = s.department_id
            INNER JOIN Courses c ON c.course_id = dc.course_id
            INNER JOIN Course_Offerings co ON co.course_id = c.course_id
            INNER JOIN Staff st ON st.staff_id = co.staff_id
            WHERE s.student_id = @student_id AND co.semester_id = @semester_id
            ORDER BY c.course_title, co.offering_id;
            """;
        var offerings = new List<CourseOffering>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value = studentId;
        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value = semesterId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            offerings.Add(new CourseOffering
            {
                Semester = reader.GetString(0).Trim(), Course = reader.GetString(1),
                Credits = Convert.ToInt32(reader[2]), Instructor = reader.GetString(3),
                OfferingId = reader.GetString(4).Trim(),
                ExamDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5), Capacity = reader.GetInt32(6)
            });
        }
        return offerings;
    }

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
