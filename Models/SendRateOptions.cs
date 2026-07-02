namespace CsvMailSender.Models;

public sealed class SendRateOptions
{
    public int MaxPerMinute { get; set; }
    public int SameDomainWaitSeconds { get; set; }
}
