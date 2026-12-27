namespace UniversityApp.Models;

public record DatabaseLog(long Id, string Action, string Table, string RecordId,
    string? OldValue, string? NewValue, DateTime Date);

public class DatabaseLogsPage
{
    public string? TableName { get; set; }
    public string? Action { get; set; }
    public int Page { get; set; }
    public int Total { get; set; }
    public List<DatabaseLog> Logs { get; set; } = new();
    public List<string> Tables { get; set; } = new();
}
