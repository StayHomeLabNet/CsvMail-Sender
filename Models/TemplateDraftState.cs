namespace CsvMailSender.Models;

public sealed class TemplateDraftState
{
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public MailBodyFormat BodyFormat { get; set; } = MailBodyFormat.Text;
    public string CcAddresses { get; set; } = string.Empty;
    public string BccAddresses { get; set; } = string.Empty;
    public string CcColumnName { get; set; } = string.Empty;
    public string BccColumnName { get; set; } = string.Empty;
    public string AttachmentColumnName { get; set; } = string.Empty;
    public List<string> CommonAttachmentPaths { get; set; } = [];
    public List<string> RequiredTags { get; set; } = [];
}
