using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task LoadStudentGradesAsync(StudentGradesPage page)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("pr_Student_Get_Grades", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value = page.StudentId!;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            page.Grades.Add(new StudentGrade(
                reader.GetString(reader.GetOrdinal("course_title")),
                Convert.ToInt32(reader["credits"]), reader["semester_id"].ToString()!.Trim(),
                reader["course_type"].ToString()!, Convert.ToInt32(reader["attempt_number"]),
                reader["grade"] == DBNull.Value ? null : Convert.ToDecimal(reader["grade"]),
                reader["result"].ToString()!));
        }
        if (await reader.NextResultAsync() && await reader.ReadAsync())
        {
            page.Progress = new GraduationProgress(Convert.ToInt32(reader["Earned Credits"]),
                reader["Required Credits"] == DBNull.Value ? null : Convert.ToInt32(reader["Required Credits"]),
                reader["Remaining Credits"] == DBNull.Value ? null : Convert.ToInt32(reader["Remaining Credits"]),
                reader["Status"].ToString() ?? "");
        }
    }
}
