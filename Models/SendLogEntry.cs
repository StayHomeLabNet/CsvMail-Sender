namespace CsvMailSender.Models;

public sealed class SendLogEntry
{
    public DateTime Timestamp { get; set; }
    public int RowNumber { get; set; }
    public string ToAddress { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public SendCampaignInfo CampaignInfo { get; set; } = new();
    public MailSendStatus Status { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}
