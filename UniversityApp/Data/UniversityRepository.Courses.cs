using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<List<string>> GetCourseUsageAsync(int id)
    {
        var usage = new List<string>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT 'Offering ' + RTRIM(offering_id) + ' (semester ' + RTRIM(semester_id) + ')'
            FROM dbo.Course_Offerings WHERE course_id = @id
            UNION ALL
            SELECT 'Department curriculum: ' + d.department_name
            FROM dbo.Department_Curriculum dc JOIN dbo.Departments d ON d.department_id = dc.department_id
            WHERE dc.course_id = @id
            UNION ALL
            SELECT 'Required by course ' + CONVERT(varchar(12), c.course_id) + ': ' + c.course_title
            FROM dbo.Prerequisite_Courses p JOIN dbo.Courses c ON c.course_id = p.course_id
            WHERE p.prerequisite_course_id = @id
            UNION ALL
            SELECT 'Has prerequisite ' + CONVERT(varchar(12), c.course_id) + ': ' + c.course_title
            FROM dbo.Prerequisite_Courses p JOIN dbo.Courses c ON c.course_id = p.prerequisite_course_id
            WHERE p.course_id = @id
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) usage.Add(reader.GetString(0));
        return usage;
    }

    public async Task DeleteCourseAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_Course_Delete", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@course_id", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<CourseCatalogPage> GetCourseCatalogAsync(string? search, int page)
    {
        var result = new CourseCatalogPage { Search = search };
        const string from = """
            FROM Courses c
            INNER JOIN Course_Types t ON t.type_id = c.type_id
            INNER JOIN Departments d ON d.department_id = c.department_id
            WHERE @search IS NULL OR CHARINDEX(@search, c.course_title) > 0
               OR CHARINDEX(@search, CONVERT(varchar(12), c.course_id)) > 0
               OR CHARINDEX(@search, d.department_name) > 0
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var count = new SqlCommand("SELECT COUNT(*) " + from, connection);
        count.Parameters.Add("@search", SqlDbType.VarChar, 150).Value = (object?)search ?? DBNull.Value;
        result.Total = Convert.ToInt32(await count.ExecuteScalarAsync());
        result.Page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(result.Total / 25.0)));
        await using var command = new SqlCommand("""
            SELECT c.course_id, c.course_title, c.credits, t.type_title, d.department_name
            """ + "\n" + from + "\nORDER BY c.course_title, c.course_id OFFSET @offset ROWS FETCH NEXT 25 ROWS ONLY;", connection);
        command.Parameters.Add("@search", SqlDbType.VarChar, 150).Value = (object?)search ?? DBNull.Value;
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (result.Page - 1) * 25;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Courses.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetByte(2), reader.GetString(3), reader.GetString(4)));
        return result;
    }

    public Task<List<RegistrationOption>> GetCourseTypesAsync() =>
        GetRegistrationOptionsAsync("SELECT type_id, type_title FROM Course_Types ORDER BY type_title");

    public async Task<CurriculumPage> GetCurriculumAsync(int? departmentId, string? search, int page, bool assignedOnly = false)
    {
        var result = new CurriculumPage { DepartmentId = departmentId, Search = search, Page = 1 };
        if (!departmentId.HasValue) return result;
        const string from = """
            FROM Courses c INNER JOIN Course_Types t ON t.type_id = c.type_id
            LEFT JOIN Department_Curriculum dc ON dc.course_id = c.course_id AND dc.department_id = @department_id
            WHERE (@search IS NULL OR CHARINDEX(@search, c.course_title) > 0
               OR CHARINDEX(@search, CONVERT(varchar(12), c.course_id)) > 0)
              AND (@assigned_only = 0 OR dc.course_id IS NOT NULL)
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var count = new SqlCommand("SELECT COUNT(*) " + from, connection);
        count.Parameters.Add("@department_id", SqlDbType.Int).Value = departmentId.Value;
        count.Parameters.Add("@assigned_only", SqlDbType.Bit).Value = assignedOnly;
        count.Parameters.Add("@search", SqlDbType.VarChar, 150).Value = (object?)search ?? DBNull.Value;
        result.Total = Convert.ToInt32(await count.ExecuteScalarAsync());
        result.Page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(result.Total / 25.0)));
        await using var command = new SqlCommand("""
            SELECT c.course_id, c.course_title, c.credits, t.type_title,
                   CASE WHEN dc.course_id IS NULL THEN 0 ELSE 1 END
            """ + "\n" + from + "\nORDER BY c.course_title, c.course_id OFFSET @offset ROWS FETCH NEXT 25 ROWS ONLY;", connection);
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = departmentId.Value;
        command.Parameters.Add("@assigned_only", SqlDbType.Bit).Value = assignedOnly;
        command.Parameters.Add("@search", SqlDbType.VarChar, 150).Value = (object?)search ?? DBNull.Value;
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (result.Page - 1) * 25;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Courses.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetByte(2), reader.GetString(3), reader.GetInt32(4) == 1));
        return result;
    }

    public async Task ChangeCurriculumAsync(int departmentId, int courseId, bool add)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(add
            ? "dbo.pr_DepartmentCurriculum_Add" : "dbo.pr_DepartmentCurriculum_Remove", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = departmentId;
        command.Parameters.Add("@course_id", SqlDbType.Int).Value = courseId;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<PrerequisiteOption>> GetPrerequisiteOptionsAsync()
    {
        var options = new List<PrerequisiteOption>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "SELECT course_id, course_title, type_id, department_id FROM Courses ORDER BY course_title", connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            options.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3)));
        return options;
    }

    public async Task<List<int>> GetPrerequisiteIdsAsync(int courseId)
    {
        var ids = new List<int>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "SELECT prerequisite_course_id FROM Prerequisite_Courses WHERE course_id = @id", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = courseId;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) ids.Add(reader.GetInt32(0));
        return ids;
    }

    public async Task<CourseEditForm?> GetCourseAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT course_id, course_title, credits, type_id, department_id FROM Courses WHERE course_id = @id
            """, connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new CourseEditForm
        {
            CourseId = reader.GetInt32(0), Title = reader.GetString(1), Credits = reader.GetByte(2),
            TypeId = reader.GetInt32(3), DepartmentId = reader.GetInt32(4)
        };
    }

    public async Task SaveCourseAsync(CourseEditForm form)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var command = new SqlCommand("dbo.pr_Course_Save", connection, transaction);
        command.CommandType = CommandType.StoredProcedure;
        var id = command.Parameters.Add("@course_id", SqlDbType.Int);
        id.Direction = ParameterDirection.InputOutput;
        id.Value = (object?)form.CourseId ?? DBNull.Value;
        command.Parameters.Add("@course_title", SqlDbType.VarChar, 150).Value = form.Title.Trim();
        command.Parameters.Add("@credits", SqlDbType.TinyInt).Value = (byte)form.Credits;
        command.Parameters.Add("@type_id", SqlDbType.Int).Value = form.TypeId!.Value;
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = form.DepartmentId!.Value;
        await command.ExecuteNonQueryAsync();
        await using var prerequisites = new SqlCommand("dbo.pr_Course_Prerequisites_Save", connection, transaction);
        prerequisites.CommandType = CommandType.StoredProcedure;
        prerequisites.Parameters.Add("@course_id", SqlDbType.Int).Value = id.Value;
        prerequisites.Parameters.Add("@prerequisite_ids", SqlDbType.VarChar, -1).Value =
            string.Join(",", form.PrerequisiteIds.Distinct());
        await prerequisites.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }
}
