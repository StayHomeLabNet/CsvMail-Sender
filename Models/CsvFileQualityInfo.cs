namespace CsvMailSender.Models;

public sealed class CsvFileQualityInfo
{
    public string FilePath { get; init; } = string.Empty;
    public string FileName => Path.GetFileName(FilePath);
    public int RowCount { get; init; }
    public int ColumnCount { get; init; }
    public long FileSizeBytes { get; init; }
    public char Delimiter { get; init; }
    public string EncodingName { get; init; } = string.Empty;
    public List<string> Headers { get; init; } = [];
    public List<string> MissingColumns { get; init; } = [];
    public List<string> ExtraColumns { get; init; } = [];
    public int RowFormatIssueCount { get; init; }
    public List<string> Warnings { get; init; } = [];

    public bool HasWarning =>
        MissingColumns.Count > 0 ||
        ExtraColumns.Count > 0 ||
        RowFormatIssueCount > 0 ||
        Warnings.Count > 0;
}
