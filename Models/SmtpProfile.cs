namespace CsvMailSender.Models;

public sealed class SmtpProfile
{
    public string Name { get; set; } = string.Empty;
    public SmtpSettings Settings { get; set; } = new();
}
