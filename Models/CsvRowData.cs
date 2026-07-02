namespace CsvMailSender.Models;

public sealed class CsvRowData
{
    public int RowNumber { get; set; }
    public string SourceFilePath { get; set; } = string.Empty;
    public Dictionary<string, string> Values { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
