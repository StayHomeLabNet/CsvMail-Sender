namespace CsvMailSender.Models;

public sealed class CsvDataSet
{
    public string FilePath { get; init; } = string.Empty;
    public bool IsFolderSource { get; init; }
    public int SourceFileCount { get; init; } = 1;
    public char Delimiter { get; init; }
    public string EncodingName { get; init; } = string.Empty;
    public string[] Headers { get; init; } = [];
    public List<CsvRowData> Rows { get; init; } = [];
    public List<CsvFileQualityInfo> FileQuality { get; init; } = [];
}
