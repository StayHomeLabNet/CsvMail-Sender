namespace CsvMailSender.Models;

public enum CsvDelimiterMode
{
    Auto,
    Comma,
    Tab,
    Pipe,
    Semicolon
}

public enum SendErrorMode
{
    Stop,
    SkipAndContinue,
    Ask
}

public enum MailSendStatus
{
    Pending,
    Sending,
    Success,
    Failed,
    Skipped
}

public enum SmtpEncryptionMode
{
    None,
    SslTls,
    StartTls
}

public enum UiMode
{
    Basic,
    Advanced
}
