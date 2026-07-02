namespace CsvMailSender.Models;

public sealed class SendHistoryItem
{
    public string LogFilePath { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public int RowNumber { get; set; }
    public string ToAddress { get; set; } = string.Empty;
    public List<string> CcAddresses { get; set; } = [];
    public List<string> BccAddresses { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public SendCampaignInfo CampaignInfo { get; set; } = new();
    public MailBodyFormat BodyFormat { get; set; } = MailBodyFormat.Text;
    public string Body { get; set; } = string.Empty;
    public bool BodyRedacted { get; set; }
    public List<string> AttachmentPaths { get; set; } = [];
    public bool AttachmentPathsRedacted { get; set; }
    public MailSendStatus Status { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public bool CanResend => !BodyRedacted && !string.IsNullOrWhiteSpace(Body) && !AttachmentPathsRedacted;
}
