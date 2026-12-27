using System.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Data;

public partial class UniversityRepository
{
    public async Task<DatabaseLogsPage> GetDatabaseLogsAsync(string? tableName, string? action, int page)
    {
        var result = new DatabaseLogsPage { TableName = tableName, Action = action };
        const string filter = """
            WHERE (@table_name IS NULL OR l.table_name = @table_name)
              AND (@action IS NULL OR l.action = @action)
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var count = new SqlCommand("SELECT COUNT(*) FROM Table_Logs l " + filter, connection);
        AddFilter(count);
        result.Total = Convert.ToInt32(await count.ExecuteScalarAsync());
        result.Page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(result.Total / 50.0)));
        await using var command = new SqlCommand("""
            SELECT l.log_id, l.action, l.table_name, l.record_id, l.old_value, l.new_value, l.action_date
            FROM Table_Logs l
            """ + "\n" + filter + "\nORDER BY l.action_date DESC, l.log_id DESC OFFSET @offset ROWS FETCH NEXT 50 ROWS ONLY;", connection);
        AddFilter(command);
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (result.Page - 1) * 50;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Logs.Add(new(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetDateTime(6)));
        return result;

        void AddFilter(SqlCommand command)
        {
            command.Parameters.Add("@table_name", SqlDbType.VarChar, 100).Value = (object?)tableName ?? DBNull.Value;
            command.Parameters.Add("@action", SqlDbType.VarChar, 10).Value = (object?)action ?? DBNull.Value;
        }
    }

    public async Task<List<string>> GetLogTableOptionsAsync()
    {
        var tables = new List<string>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("SELECT DISTINCT table_name FROM Table_Logs ORDER BY table_name", connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) tables.Add(reader.GetString(0));
        return tables;
    }

    public async Task<bool> DeleteDatabaseLogAsync(long logId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.pr_Log_Delete", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@log_id", SqlDbType.BigInt).Value = logId;
        var deleted = command.Parameters.Add("@deleted", SqlDbType.Bit);
        deleted.Direction = ParameterDirection.Output;
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
        return Convert.ToBoolean(deleted.Value);
    }
}
