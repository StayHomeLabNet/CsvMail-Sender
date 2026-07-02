namespace CsvMailSender.Models;

public sealed class TemplateBackupInfo
{
    public string TemplateName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
