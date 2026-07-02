using CsvMailSender.Models;
using CsvMailSender.Utils;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Text;

namespace CsvMailSender.Services;

public class SmtpMailSender
{
    public virtual async Task SendAsync(SmtpSettings settings, GeneratedMail mail, CancellationToken cancellationToken)
    {
        ValidateSettings(settings);

        var message = BuildMessage(settings, mail.ToAddress, mail.CcAddresses, mail.BccAddresses, mail.Subject, mail.Body, mail.BodyFormat, mail.AttachmentPaths);
        await WithConnectedClientAsync(settings, client => client.SendAsync(message, cancellationToken), cancellationToken);
    }

    public async Task SendTestMailAsync(SmtpSettings settings, string toAddress, CancellationToken cancellationToken)
    {
        ValidateSettings(settings);
        if (!EmailValidator.IsValid(toAddress))
        {
            throw new InvalidOperationException("Test recipient address is invalid.");
        }

        var subject = $"CsvMailSender Test {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
        var body = "This is a test email from CsvMailSender.";
        var message = BuildMessage(settings, toAddress, [], [], subject, body, MailBodyFormat.Text, []);
        await WithConnectedClientAsync(settings, client => client.SendAsync(message, cancellationToken), cancellationToken);
    }

    public async Task SendPreviewTestMailAsync(SmtpSettings settings, GeneratedMail mail, string toAddress, CancellationToken cancellationToken)
    {
        ValidateSettings(settings);
        if (!EmailValidator.IsValid(toAddress))
        {
            throw new InvalidOperationException("Test recipient address is invalid.");
        }

        var subject = $"[Preview Test] {mail.Subject}";
        var message = BuildMessage(settings, toAddress, [], [], subject, mail.Body, mail.BodyFormat, mail.AttachmentPaths);
        await WithConnectedClientAsync(settings, client => client.SendAsync(message, cancellationToken), cancellationToken);
    }

    private static async Task WithConnectedClientAsync(
        SmtpSettings settings,
        Func<SmtpClient, Task> action,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient(settings);

        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, ToSecureSocketOptions(settings.EncryptionMode), cancellationToken);
            if (settings.UseAuthentication)
            {
                await client.AuthenticateAsync(settings.UserName, DpapiUtil.Unprotect(settings.PasswordEncrypted), cancellationToken);
            }

            await action(client);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"SMTP send failed: {ex.Message}", ex);
        }
    }

    private static MimeMessage BuildMessage(
        SmtpSettings settings,
        string toAddress,
        IReadOnlyList<string> ccAddresses,
        IReadOnlyList<string> bccAddresses,
        string subject,
        string body,
        MailBodyFormat bodyFormat,
        IReadOnlyList<string> attachmentPaths)
    {
        var message = new MimeMessage();
        message.From.Add(string.IsNullOrWhiteSpace(settings.FromName)
            ? MailboxAddress.Parse(settings.FromAddress)
            : new MailboxAddress(settings.FromName, settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(toAddress));
        foreach (var ccAddress in ccAddresses.Where(address => !string.IsNullOrWhiteSpace(address)))
        {
            message.Cc.Add(MailboxAddress.Parse(ccAddress));
        }

        foreach (var bccAddress in bccAddresses.Where(address => !string.IsNullOrWhiteSpace(address)))
        {
            message.Bcc.Add(MailboxAddress.Parse(bccAddress));
        }

        message.Subject = subject;
        var builder = new BodyBuilder();
        if (bodyFormat == MailBodyFormat.Html)
        {
            builder.HtmlBody = body;
        }
        else
        {
            builder.TextBody = body;
        }

        var missingAttachmentPaths = attachmentPaths
            .Where(path => !string.IsNullOrWhiteSpace(path) && !File.Exists(path))
            .ToArray();
        if (missingAttachmentPaths.Length > 0)
        {
            throw new InvalidOperationException($"Attachment files not found: {string.Join(", ", missingAttachmentPaths)}");
        }

        foreach (var attachmentPath in attachmentPaths.Where(path => !string.IsNullOrWhiteSpace(path)))
        {
            builder.Attachments.Add(attachmentPath);
        }

        message.Body = builder.ToMessageBody();
        return message;
    }

    private static SecureSocketOptions ToSecureSocketOptions(SmtpEncryptionMode mode)
    {
        return mode switch
        {
            SmtpEncryptionMode.None => SecureSocketOptions.None,
            SmtpEncryptionMode.SslTls => SecureSocketOptions.SslOnConnect,
            SmtpEncryptionMode.StartTls => SecureSocketOptions.StartTls,
            _ => SecureSocketOptions.StartTls
        };
    }

    private static SmtpClient CreateClient(SmtpSettings settings)
    {
        var client = new SmtpClient
        {
            Timeout = 30000
        };

        if (settings.AllowInvalidServerCertificate)
        {
            client.ServerCertificateValidationCallback = (_, _, _, _) => true;
        }

        return client;
    }

    private static void ValidateSettings(SmtpSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new InvalidOperationException("SMTP host is required.");
        }

        if (!EmailValidator.IsValid(settings.FromAddress))
        {
            throw new InvalidOperationException("From address is invalid.");
        }

        if (settings.UseAuthentication && string.IsNullOrWhiteSpace(settings.UserName))
        {
            throw new InvalidOperationException("SMTP user name is required.");
        }
    }
}
