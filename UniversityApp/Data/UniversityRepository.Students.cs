using Microsoft.Data.SqlClient;
using System.Data;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<List<PlannerOffering>> GetPlannerOfferingsAsync(string studentId, string semesterId)
    {
        const string query = """
            SELECT c.course_id, c.course_title, co.offering_id, co.group_number,
                   CONCAT(st.first_name, ' ', st.last_name), c.credits,
                   co.capacity - (SELECT COUNT(*) FROM Enrollments e WHERE e.offering_id = co.offering_id) AS remaining,
                   CASE WHEN EXISTS (SELECT 1 FROM Enrollments e
                       WHERE e.offering_id = co.offering_id AND e.student_id = @student_id) THEN 1 ELSE 0 END AS enrolled,
                   cs.day, cs.start_time, cs.end_time,
                   CASE WHEN dc.course_id IS NULL THEN 0 ELSE 1 END AS in_department
            FROM Students s
            CROSS JOIN Courses c
            LEFT JOIN Department_Curriculum dc ON dc.department_id = s.department_id AND dc.course_id = c.course_id
            INNER JOIN Course_Offerings co ON co.course_id = c.course_id
            INNER JOIN Staff st ON st.staff_id = co.staff_id
            LEFT JOIN Course_Schedule cs ON cs.offering_id = co.offering_id
            WHERE s.student_id = @student_id AND co.semester_id = @semester_id
              AND (dc.course_id IS NOT NULL OR EXISTS (
                  SELECT 1 FROM Enrollments e WHERE e.student_id = @student_id AND e.offering_id = co.offering_id))
            ORDER BY c.course_title, co.group_number, cs.day, cs.start_time;
            """;
        var offerings = new Dictionary<string, PlannerOffering>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value = studentId;
        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value = semesterId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var id = reader.GetString(2).Trim();
            if (!offerings.TryGetValue(id, out var offering))
            {
                offering = new PlannerOffering
                {
                    CourseId = reader.GetInt32(0), Course = reader.GetString(1), OfferingId = id,
                    Group = reader.GetInt32(3), Instructor = reader.GetString(4),
                    Credits = Convert.ToInt32(reader[5]), Remaining = reader.GetInt32(6),
                    Enrolled = reader.GetInt32(7) == 1, InDepartment = reader.GetInt32(11) == 1
                };
                offerings.Add(id, offering);
            }
            if (!reader.IsDBNull(8))
            {
                var start = reader.GetTimeSpan(9);
                var end = reader.GetTimeSpan(10);
                offering.Meetings.Add(new PlannerMeeting(reader.GetByte(8),
                    (int)start.TotalMinutes, (int)end.TotalMinutes));
            }
        }
        return offerings.Values.ToList();
    }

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
