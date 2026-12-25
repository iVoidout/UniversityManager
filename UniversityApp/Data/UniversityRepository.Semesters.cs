using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<SemesterManagementPage> GetSemesterManagementAsync()
    {
        var page = new SemesterManagementPage();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT s.semester_id, t.type_title, s.start_date, s.end_date, s.is_current
            FROM Semesters s INNER JOIN Semester_Types t ON t.type_id = s.semester_type
            ORDER BY s.start_date DESC, s.semester_id DESC
            """, connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            page.Semesters.Add(new(reader.GetString(0).Trim(), reader.GetString(1),
                reader.GetDateTime(2), reader.GetDateTime(3), reader.GetBoolean(4)));
        return page;
    }

    public Task<List<RegistrationOption>> GetSemesterTypesAsync() =>
        GetRegistrationOptionsAsync("SELECT type_id, type_title FROM Semester_Types ORDER BY type_title");

    public async Task<SemesterForm?> GetSemesterFormAsync(string id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT semester_id, semester_type, start_date, end_date FROM Semesters WHERE semester_id = @id
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Char, 4).Value = id;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new SemesterForm
        {
            SemesterId = reader.GetString(0).Trim(), TypeId = reader.GetInt32(1),
            StartDate = reader.GetDateTime(2), EndDate = reader.GetDateTime(3)
        };
    }

    public async Task SaveSemesterAsync(SemesterForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_Semester_Save", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value = form.SemesterId.Trim();
        command.Parameters.Add("@semester_type", SqlDbType.Int).Value = form.TypeId!.Value;
        command.Parameters.Add("@start_date", SqlDbType.Date).Value = form.StartDate!.Value;
        command.Parameters.Add("@end_date", SqlDbType.Date).Value = form.EndDate!.Value;
        command.Parameters.Add("@is_new", SqlDbType.Bit).Value = form.IsNew;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task SetCurrentSemesterAsync(string id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_Semester_Set_Current", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@semester_id", SqlDbType.Char, 4).Value = id;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
