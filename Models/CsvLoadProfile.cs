namespace CsvMailSender.Models;

public sealed class CsvLoadProfile
{
    public string Name { get; set; } = string.Empty;
    public string CsvPath { get; set; } = string.Empty;
    public CsvDelimiterMode DelimiterMode { get; set; } = CsvDelimiterMode.Auto;
    public string EmailColumnName { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public bool WatchFolder { get; set; }
    public int SendIntervalSeconds { get; set; } = 5;
    public int MaxPerMinute { get; set; }
    public int SameDomainWaitSeconds { get; set; }
}
