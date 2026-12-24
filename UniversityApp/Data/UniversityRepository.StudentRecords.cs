using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<StudentEditForm?> GetStudentRecordAsync(string studentId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT student_id, national_id, first_name, last_name, gender, birth_date, phone,
                   department_id, entry_semester_id, status_id
            FROM Students WHERE student_id = @id
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Char, 10).Value = studentId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new StudentEditForm
        {
            StudentId = reader.GetString(0).Trim(), NationalId = reader.GetString(1).Trim(),
            FirstName = reader.GetString(2), LastName = reader.GetString(3),
            Gender = reader.IsDBNull(4) ? null : reader.GetByte(4),
            BirthDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            Phone = reader.IsDBNull(6) ? null : reader.GetString(6),
            DepartmentId = reader.GetInt32(7), EntrySemesterId = reader.GetString(8).Trim(),
            StatusId = reader.GetInt32(9)
        };
    }

    public async Task UpdateStudentRecordAsync(StudentEditForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("pr_Student_Update", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@student_id", SqlDbType.Char, 10).Value = form.StudentId;
        command.Parameters.Add("@first_name", SqlDbType.VarChar, 100).Value = form.FirstName.Trim();
        command.Parameters.Add("@last_name", SqlDbType.VarChar, 100).Value = form.LastName.Trim();
        command.Parameters.Add("@gender", SqlDbType.TinyInt).Value = (object?)form.Gender ?? DBNull.Value;
        command.Parameters.Add("@birth_date", SqlDbType.Date).Value = (object?)form.BirthDate ?? DBNull.Value;
        command.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value =
            string.IsNullOrWhiteSpace(form.Phone) ? DBNull.Value : form.Phone.Trim();
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = form.DepartmentId!.Value;
        command.Parameters.Add("@entry_semester_id", SqlDbType.Char, 4).Value = form.EntrySemesterId!;
        command.Parameters.Add("@status_id", SqlDbType.Int).Value = form.StatusId!.Value;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
