using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<StaffRecordsPage> GetStaffRecordsAsync(string? search, int page, bool academicRolesOnly = false)
    {
        var result = new StaffRecordsPage { Search = search };
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        const string filter = """
            WHERE (@academic_only = 0 OR s.role_id IN (1, 2))
              AND (@search IS NULL OR CHARINDEX(@search, CONVERT(varchar(12), s.staff_id)) > 0
               OR CHARINDEX(@search, s.national_id) > 0
               OR CHARINDEX(@search, CONCAT(s.first_name, ' ', s.last_name)) > 0)
            """;
        await using var count = new SqlCommand("SELECT COUNT(*) FROM Staff s " + filter, connection);
        count.Parameters.Add("@search", SqlDbType.VarChar, 100).Value = (object?)search ?? DBNull.Value;
        count.Parameters.Add("@academic_only", SqlDbType.Bit).Value = academicRolesOnly;
        result.Total = Convert.ToInt32(await count.ExecuteScalarAsync());
        result.Page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(result.Total / 25.0)));
        await using var command = new SqlCommand("""
            SELECT s.staff_id, s.first_name + ' ' + s.last_name, d.department_name, r.role_title
            FROM Staff s INNER JOIN Departments d ON d.department_id = s.department_id
            INNER JOIN Staff_Roles r ON r.role_id = s.role_id
            """ + "\n" + filter + "\nORDER BY s.staff_id OFFSET @offset ROWS FETCH NEXT 25 ROWS ONLY;", connection);
        command.Parameters.Add("@search", SqlDbType.VarChar, 100).Value = (object?)search ?? DBNull.Value;
        command.Parameters.Add("@academic_only", SqlDbType.Bit).Value = academicRolesOnly;
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (result.Page - 1) * 25;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Records.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        return result;
    }

    public async Task<StaffEditForm?> GetStaffRecordAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT s.staff_id, s.national_id, s.first_name, s.last_name, s.gender, s.birth_date,
                   s.phone, s.hiring_date, s.role_id, d.department_name, r.role_title, i.degree, i.specialization, s.department_id, i.staff_id
            FROM Staff s INNER JOIN Departments d ON d.department_id = s.department_id
            INNER JOIN Staff_Roles r ON r.role_id = s.role_id
            LEFT JOIN Instructors i ON i.staff_id = s.staff_id WHERE s.staff_id = @id
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new StaffEditForm
        {
            StaffId = reader.GetInt32(0), NationalId = reader.GetString(1).Trim(),
            FirstName = reader.GetString(2), LastName = reader.GetString(3),
            Gender = reader.IsDBNull(4) ? null : reader.GetByte(4),
            BirthDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            Phone = reader.IsDBNull(6) ? null : reader.GetString(6),
            HiringDate = reader.GetDateTime(7), RoleId = reader.GetInt32(8),
            Department = reader.GetString(9), Role = reader.GetString(10),
            Degree = reader.IsDBNull(11) ? null : reader.GetString(11),
            Specialization = reader.IsDBNull(12) ? null : reader.GetString(12),
            DepartmentId = reader.GetInt32(13), IsInstructor = !reader.IsDBNull(14)
        };
    }

    public async Task UpdateStaffRecordAsync(StaffEditForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_Staff_Update", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@staff_id", SqlDbType.Int).Value = form.StaffId;
        command.Parameters.Add("@first_name", SqlDbType.VarChar, 100).Value = form.FirstName.Trim();
        command.Parameters.Add("@last_name", SqlDbType.VarChar, 100).Value = form.LastName.Trim();
        command.Parameters.Add("@gender", SqlDbType.TinyInt).Value = (object?)form.Gender ?? DBNull.Value;
        command.Parameters.Add("@birth_date", SqlDbType.Date).Value = (object?)form.BirthDate ?? DBNull.Value;
        command.Parameters.Add("@phone", SqlDbType.VarChar, 15).Value = (object?)form.Phone?.Trim() ?? DBNull.Value;
        command.Parameters.Add("@hiring_date", SqlDbType.Date).Value = form.HiringDate!.Value;
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = form.DepartmentId!.Value;
        command.Parameters.Add("@role_id", SqlDbType.Int).Value = form.RoleId;
        command.Parameters.Add("@is_instructor", SqlDbType.Bit).Value = form.IsInstructor;
        command.Parameters.Add("@degree", SqlDbType.VarChar, 100).Value = (object?)form.Degree?.Trim() ?? DBNull.Value;
        command.Parameters.Add("@specialization", SqlDbType.VarChar, 100).Value = (object?)form.Specialization?.Trim() ?? DBNull.Value;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<StaffAccountViewModel>> GetStaffAccountsAsync(
    string? search)
    {
        const string query = """
            SELECT
                s.staff_id,
                s.first_name,
                s.last_name,
                s.national_id,
                d.department_name,
                r.role_title,
                CASE WHEN i.staff_id IS NOT NULL THEN 1 ELSE 0 END AS is_instructor
            FROM Staff s
            INNER JOIN Departments d
                ON d.department_id = s.department_id
            INNER JOIN Staff_Roles r
                ON r.role_id = s.role_id
            LEFT JOIN Instructors i
                ON i.staff_id = s.staff_id
            WHERE
            s.role_id IN (1, 2)
            AND (
                @search IS NULL
                OR CHARINDEX(@search, CONVERT(varchar(12), s.staff_id)) > 0
                OR CHARINDEX(@search, s.national_id) > 0
                OR CHARINDEX(@search,
                    CONCAT(s.first_name, ' ', s.last_name)) > 0
                )
            """;

        var records = new List<StaffAccountViewModel>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);

        command.Parameters.Add("@search", SqlDbType.VarChar, 100)
            .Value = (object?)search ?? DBNull.Value;

        await connection.OpenAsync();

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            records.Add(new StaffAccountViewModel
            {
                StaffId = reader.GetInt32(0),
                FirstName = reader.GetString(1),
                LastName = reader.GetString(2),
                NationalId = reader.GetString(3).Trim(),
                Department = reader.GetString(4),
                StaffRole = reader.GetString(5),
                IsInstructor = reader.GetInt32(6) == 1
            });
        }

        return records;
    }
}
