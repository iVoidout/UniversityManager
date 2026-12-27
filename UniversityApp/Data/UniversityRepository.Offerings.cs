using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task DeleteOfferingAsync(string offeringId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_CourseOffering_Delete", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@offering_id", SqlDbType.Char, 11).Value = offeringId;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public Task<List<RegistrationOption>> GetCourseOptionsAsync() =>
        GetRegistrationOptionsAsync("SELECT course_id, course_title FROM Courses ORDER BY course_title");

    public Task<List<RegistrationOption>> GetInstructorOptionsAsync() =>
        GetRegistrationOptionsAsync("""
            SELECT s.staff_id, s.first_name + ' ' + s.last_name
            FROM Instructors i INNER JOIN Staff s ON s.staff_id = i.staff_id ORDER BY s.last_name
            """);

    public Task<List<RegistrationOption>> GetRoomOptionsAsync() =>
        GetRegistrationOptionsAsync("""
            SELECT room_id, room_number + ' · Floor ' + CONVERT(varchar(12), floor)
            FROM Classrooms WHERE available = 1 ORDER BY room_number
            """);

    public async Task AddOfferingAsync(OfferingForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("pr_CourseOffering_Add", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@course_id", SqlDbType.Int).Value = form.CourseId!.Value;
        command.Parameters.Add("@staff_id", SqlDbType.Int).Value = form.StaffId!.Value;
        command.Parameters.Add("@capacity", SqlDbType.Int).Value = form.Capacity!.Value;
        command.Parameters.Add("@exam_date", SqlDbType.Date).Value = (object?)form.ExamDate ?? DBNull.Value;
        command.Parameters.Add("@current_semester_id", SqlDbType.Char, 4).Value = form.SemesterId!;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task AddScheduleAsync(ScheduleForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("pr_CourseSchedule_Add", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@offering_id", SqlDbType.Char, 11).Value = form.OfferingId!;
        command.Parameters.Add("@day", SqlDbType.TinyInt).Value = form.Day!.Value;
        command.Parameters.Add("@start_time", SqlDbType.Time).Value = form.StartTime!.Value;
        command.Parameters.Add("@end_time", SqlDbType.Time).Value = form.EndTime!.Value;
        command.Parameters.Add("@room_id", SqlDbType.Int).Value = form.RoomId!.Value;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<ScheduleEntry>> GetScheduleEntriesAsync(string offeringId)
    {
        var entries = new List<ScheduleEntry>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT cs.day, cs.start_time, cs.end_time, cr.room_number
            FROM Course_Schedule cs INNER JOIN Classrooms cr ON cr.room_id = cs.room_id
            WHERE cs.offering_id = @id ORDER BY cs.day, cs.start_time
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Char, 11).Value = offeringId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        string[] days = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];
        while (await reader.ReadAsync())
            entries.Add(new ScheduleEntry(days[reader.GetByte(0) - 1], reader.GetTimeSpan(1),
                reader.GetTimeSpan(2), reader.GetString(3)));
        return entries;
    }
}
