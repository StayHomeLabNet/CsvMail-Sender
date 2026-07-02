namespace CsvMailSender.Models;

public sealed class SendLogOptions
{
    public bool SaveBody { get; set; }
    public bool SaveBcc { get; set; }
    public bool SaveAttachmentPaths { get; set; }
    public bool SaveAttachmentFileNames { get; set; } = true;
    public bool AutoDeleteOldLogs { get; set; } = true;
    public int RetentionDays { get; set; } = 90;
}
