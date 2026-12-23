using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<List<TeachingMeeting>> GetTeachingScheduleAsync(int instructorId, string? semesterId)
    {
        var result = new List<TeachingMeeting>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT c.course_title, co.offering_id, cs.day, cs.start_time, cs.end_time, cr.room_number
            FROM Course_Offerings co INNER JOIN Courses c ON c.course_id = co.course_id
            INNER JOIN Course_Schedule cs ON cs.offering_id = co.offering_id
            INNER JOIN Classrooms cr ON cr.room_id = cs.room_id
            WHERE co.staff_id = @staff AND (@semester IS NULL OR co.semester_id = @semester)
            ORDER BY cs.day, cs.start_time
            """, connection);
        command.Parameters.Add("@staff", SqlDbType.Int).Value = instructorId;
        command.Parameters.Add("@semester", SqlDbType.Char, 4).Value = (object?)semesterId ?? DBNull.Value;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        string[] days = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];
        while (await reader.ReadAsync())
            result.Add(new(reader.GetString(0), reader.GetString(1).Trim(),
                new(days[reader.GetByte(2) - 1], reader.GetTimeSpan(3), reader.GetTimeSpan(4), reader.GetString(5))));
        return result;
    }

    public async Task<List<InstructorOffering>> GetInstructorOfferingsAsync(int instructorId, string? semesterId)
    {
        var result = new List<InstructorOffering>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT co.offering_id, c.course_title, co.semester_id
            FROM Course_Offerings co INNER JOIN Courses c ON c.course_id = co.course_id
            WHERE co.staff_id = @staff AND (@semester IS NULL OR co.semester_id = @semester)
            ORDER BY co.semester_id DESC, c.course_title, co.offering_id
            """, connection);
        command.Parameters.Add("@staff", SqlDbType.Int).Value = instructorId;
        command.Parameters.Add("@semester", SqlDbType.Char, 4).Value = (object?)semesterId ?? DBNull.Value;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new(reader.GetString(0).Trim(), reader.GetString(1), reader.GetString(2).Trim()));
        return result;
    }

    public async Task<List<RosterStudent>> GetOfferingRosterAsync(string offeringId)
    {
        var result = new List<RosterStudent>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT e.enrollment_id, s.student_id, s.first_name + ' ' + s.last_name, g.grade
            FROM Enrollments e INNER JOIN Students s ON s.student_id = e.student_id
            LEFT JOIN Grades g ON g.enrollment_id = e.enrollment_id
            WHERE e.offering_id = @offering ORDER BY s.last_name, s.first_name
            """, connection);
        command.Parameters.Add("@offering", SqlDbType.Char, 11).Value = offeringId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new(reader.GetInt32(0), reader.GetString(1).Trim(), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3)));
        return result;
    }

    public async Task<bool> SaveGradeAsync(GradeForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var check = new SqlCommand("""
            SELECT COUNT(*) FROM Enrollments WHERE enrollment_id = @enrollment AND offering_id = @offering
            """, connection);
        check.Parameters.Add("@enrollment", SqlDbType.Int).Value = form.EnrollmentId!.Value;
        check.Parameters.Add("@offering", SqlDbType.Char, 11).Value = form.OfferingId!;
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) == 0) return false;
        await using var command = new SqlCommand("pr_Grade_Add", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@enrollment_id", SqlDbType.Int).Value = form.EnrollmentId.Value;
        var grade = command.Parameters.Add("@grade", SqlDbType.Decimal);
        grade.Precision = 4;
        grade.Scale = 2;
        grade.Value = form.Grade!.Value;
        await command.ExecuteNonQueryAsync();
        return true;
    }
}
