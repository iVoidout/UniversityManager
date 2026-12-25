using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<DepartmentManagementPage> GetDepartmentManagementAsync(string? search, int page)
    {
        var result = new DepartmentManagementPage { Search = search };
        const string filter = """
            WHERE @search IS NULL OR CHARINDEX(@search, d.department_name) > 0
               OR CHARINDEX(@search, CONVERT(varchar(12), d.department_id)) > 0
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var count = new SqlCommand("SELECT COUNT(*) FROM Departments d " + filter, connection);
        count.Parameters.Add("@search", SqlDbType.VarChar, 100).Value = (object?)search ?? DBNull.Value;
        result.Total = Convert.ToInt32(await count.ExecuteScalarAsync());
        result.Page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(result.Total / 25.0)));
        await using var command = new SqlCommand("""
            SELECT d.department_id, d.department_name, d.required_graduation_credits,
                   CASE WHEN s.staff_id IS NULL THEN NULL ELSE CONCAT(s.first_name, ' ', s.last_name) END
            FROM Departments d LEFT JOIN Staff s ON s.staff_id = d.department_head_id
            """ + "\n" + filter + "\nORDER BY d.department_name, d.department_id OFFSET @offset ROWS FETCH NEXT 25 ROWS ONLY;", connection);
        command.Parameters.Add("@search", SqlDbType.VarChar, 100).Value = (object?)search ?? DBNull.Value;
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (result.Page - 1) * 25;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Departments.Add(new(reader.GetInt32(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2), reader.IsDBNull(3) ? null : reader.GetString(3)));
        return result;
    }

    public async Task<DepartmentForm?> GetDepartmentFormAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT d.department_id, d.department_name, d.required_graduation_credits, d.department_head_id,
                   CASE WHEN i.staff_id IS NULL THEN 0 ELSE 1 END
            FROM Departments d LEFT JOIN Instructors i ON i.staff_id = d.department_head_id
            WHERE d.department_id = @id
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new DepartmentForm
        {
            DepartmentId = reader.GetInt32(0), Name = reader.GetString(1),
            RequiredCredits = reader.IsDBNull(2) ? null : reader.GetInt32(2),
            HeadId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
            CurrentHeadId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
            CurrentHeadIsInstructor = reader.GetInt32(4) == 1
        };
    }

    public async Task<List<DepartmentHeadOption>> GetDepartmentHeadOptionsAsync(int departmentId)
    {
        var options = new List<DepartmentHeadOption>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT s.staff_id, CONCAT(s.first_name, ' ', s.last_name),
                   CASE WHEN i.staff_id IS NULL THEN 0 ELSE 1 END
            FROM Staff s LEFT JOIN Instructors i ON i.staff_id = s.staff_id
            WHERE s.department_id = @id ORDER BY s.last_name, s.first_name
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = departmentId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            options.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2) == 1));
        return options;
    }

    public async Task SaveDepartmentAsync(DepartmentForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        await using var command = new SqlCommand("dbo.pr_Department_Save", connection, transaction);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = (object?)form.DepartmentId ?? DBNull.Value;
        command.Parameters.Add("@department_name", SqlDbType.VarChar, 100).Value = form.Name.Trim();
        command.Parameters.Add("@required_credits", SqlDbType.Int).Value = (object?)form.RequiredCredits ?? DBNull.Value;
        await command.ExecuteNonQueryAsync();
        if (form.DepartmentId.HasValue)
        {
            await using var head = new SqlCommand("dbo.pr_Department_Head_Update", connection, transaction);
            head.CommandType = CommandType.StoredProcedure;
            head.Parameters.Add("@department_id", SqlDbType.Int).Value = form.DepartmentId.Value;
            head.Parameters.Add("@head_id", SqlDbType.Int).Value = (object?)form.HeadId ?? DBNull.Value;
            head.Parameters.Add("@expected_head_id", SqlDbType.Int).Value = (object?)form.CurrentHeadId ?? DBNull.Value;
            head.Parameters.Add("@previous_head_role_id", SqlDbType.Int).Value = (object?)form.PreviousHeadRoleId ?? DBNull.Value;
            await head.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
    }
}
