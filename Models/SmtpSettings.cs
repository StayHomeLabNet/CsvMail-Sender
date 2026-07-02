namespace CsvMailSender.Models;

public sealed class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public SmtpEncryptionMode EncryptionMode { get; set; } = SmtpEncryptionMode.StartTls;
    public bool AllowInvalidServerCertificate { get; set; }
    public bool UseAuthentication { get; set; } = true;
    public string UserName { get; set; } = string.Empty;
    public string PasswordEncrypted { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string TestToAddress { get; set; } = string.Empty;
}
