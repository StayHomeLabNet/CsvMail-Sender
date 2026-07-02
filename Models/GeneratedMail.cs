namespace CsvMailSender.Models;

public sealed class GeneratedMail
{
    public int RowNumber { get; set; }
    public string SourceFilePath { get; set; } = string.Empty;
    public Dictionary<string, string> SourceValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string ToAddress { get; set; } = string.Empty;
    public List<string> CcAddresses { get; set; } = [];
    public List<string> BccAddresses { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public MailBodyFormat BodyFormat { get; set; } = MailBodyFormat.Text;
    public List<string> AttachmentPaths { get; set; } = [];
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = [];
    public string ErrorMessage { get; set; } = string.Empty;
}
