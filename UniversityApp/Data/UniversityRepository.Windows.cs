using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<List<EnrollmentWindow>> GetEnrollmentWindowsAsync(
        string? studentId = null, string? semesterId = null)
    {
        var windows = new List<EnrollmentWindow>();
        await using var connection = new SqlConnection(_connectionString);
        const string query = """
            SELECT w.department_id, d.department_name, w.semester_id,
                   w.enrollment_start_utc, w.enrollment_end_utc, w.withdrawal_deadline_utc
            FROM Enrollment_Windows w
            INNER JOIN Departments d ON d.department_id = w.department_id
            WHERE (@student IS NULL OR EXISTS (
                SELECT 1 FROM Students s WHERE s.student_id = @student AND s.department_id = w.department_id))
              AND (@semester IS NULL OR w.semester_id = @semester)
            ORDER BY w.semester_id DESC, d.department_name
            """;
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@student", SqlDbType.Char, 10).Value = (object?)studentId ?? DBNull.Value;
        command.Parameters.Add("@semester", SqlDbType.Char, 4).Value = (object?)semesterId ?? DBNull.Value;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            windows.Add(new EnrollmentWindow
            {
                DepartmentId = reader.GetInt32(0), DepartmentName = reader.GetString(1),
                SemesterId = reader.GetString(2).Trim(),
                StartUtc = reader.GetDateTime(3), EndUtc = reader.GetDateTime(4),
                WithdrawalUtc = reader.GetDateTime(5)
            });
        }
        return windows;
    }

    public async Task SaveEnrollmentWindowAsync(EnrollmentWindowPage page)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("pr_EnrollmentWindow_Save", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = page.DepartmentId!.Value;
        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value = page.SemesterId!;
        command.Parameters.Add("@start_utc", SqlDbType.DateTime2).Value = page.StartUtc!.Value;
        command.Parameters.Add("@end_utc", SqlDbType.DateTime2).Value = page.EndUtc!.Value;
        command.Parameters.Add("@withdrawal_utc", SqlDbType.DateTime2).Value = page.WithdrawalUtc!.Value;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
