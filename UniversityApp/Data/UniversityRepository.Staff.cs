using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public Task<List<RegistrationOption>> GetStaffRolesAsync() =>
        GetRegistrationOptionsAsync("SELECT role_id, role_title FROM Staff_Roles ORDER BY role_id");

    public async Task<int> RegisterStaffAsync(StaffRegistrationViewModel staff)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_Staff_Register", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@first_name", SqlDbType.VarChar, 100).Value = staff.FirstName.Trim();
        command.Parameters.Add("@last_name", SqlDbType.VarChar, 100).Value = staff.LastName.Trim();
        command.Parameters.Add("@national_id", SqlDbType.VarChar, 100).Value = staff.NationalId.Trim();
        command.Parameters.Add("@gender", SqlDbType.TinyInt).Value = (object?)staff.Gender ?? DBNull.Value;
        command.Parameters.Add("@birth_date", SqlDbType.Date).Value = (object?)staff.BirthDate ?? DBNull.Value;
        command.Parameters.Add("@phone", SqlDbType.VarChar, 15).Value =
            string.IsNullOrWhiteSpace(staff.Phone) ? DBNull.Value : staff.Phone.Trim();
        command.Parameters.Add("@department_id", SqlDbType.Int).Value = staff.DepartmentId!.Value;
        command.Parameters.Add("@role_id", SqlDbType.Int).Value = staff.RoleId!.Value;
        command.Parameters.Add("@hiring_date", SqlDbType.Date).Value = staff.HiringDate!.Value;
        command.Parameters.Add("@degree", SqlDbType.VarChar, 100).Value =
            staff.RoleId == 1 && !string.IsNullOrWhiteSpace(staff.Degree) ? staff.Degree.Trim() : DBNull.Value;
        command.Parameters.Add("@specialization", SqlDbType.VarChar, 100).Value =
            staff.RoleId == 1 && !string.IsNullOrWhiteSpace(staff.Specialization) ? staff.Specialization.Trim() : DBNull.Value;
        var id = command.Parameters.Add("@staff_id", SqlDbType.Int);
        id.Direction = ParameterDirection.Output;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
        return (int)id.Value;
    }
}
