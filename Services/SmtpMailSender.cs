using CsvMailSender.Models;
using CsvMailSender.Utils;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace CsvMailSender.Services;

public class SmtpMailSender
{
    private readonly AsyncLocal<BatchSmtpSession?> _activeBatchSession = new();

    public IAsyncDisposable BeginBatchSession()
    {
        var previous = _activeBatchSession.Value;
        var session = new BatchSmtpSession(() => _activeBatchSession.Value = previous);
        _activeBatchSession.Value = session;
        return session;
    }

    public virtual async Task SendAsync(SmtpSettings settings, GeneratedMail mail, CancellationToken cancellationToken)
    {
        ValidateSettings(settings);

        var message = BuildMessage(settings, mail.ToAddress, mail.CcAddresses, mail.BccAddresses, mail.Subject, mail.Body, mail.BodyFormat, mail.AttachmentPaths);
        if (_activeBatchSession.Value is { } batchSession)
        {
            await batchSession.SendAsync(settings, message, cancellationToken).ConfigureAwait(false);
            return;
        }

        await WithConnectedClientAsync(settings, client => client.SendAsync(message, cancellationToken), cancellationToken).ConfigureAwait(false);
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
            await ConnectAndAuthenticateAsync(client, settings, cancellationToken).ConfigureAwait(false);
            await action(client).ConfigureAwait(false);
            await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);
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

    private static async Task ConnectAndAuthenticateAsync(SmtpClient client, SmtpSettings settings, CancellationToken cancellationToken)
    {
        await client.ConnectAsync(settings.Host, settings.Port, ToSecureSocketOptions(settings.EncryptionMode), cancellationToken).ConfigureAwait(false);
        if (settings.UseAuthentication)
        {
            await client.AuthenticateAsync(settings.UserName, DpapiUtil.Unprotect(settings.PasswordEncrypted), cancellationToken).ConfigureAwait(false);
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
        if (!EmailValidator.TryParseMailbox(settings.FromAddress, out var parsedFrom))
        {
            throw new InvalidOperationException("From address is invalid.");
        }

        message.From.Add(string.IsNullOrWhiteSpace(settings.FromName)
            ? parsedFrom
            : new MailboxAddress(settings.FromName, parsedFrom.Address));

        if (!EmailValidator.TryParseMailbox(toAddress, out var parsedTo))
        {
            throw new InvalidOperationException("Invalid email address.");
        }

        message.To.Add(parsedTo);

        foreach (var ccAddress in ccAddresses.Where(address => !string.IsNullOrWhiteSpace(address)))
        {
            if (!EmailValidator.TryParseMailbox(ccAddress, out var parsedCc))
            {
                throw new InvalidOperationException($"Invalid CC address(es): {ccAddress}");
            }

            message.Cc.Add(parsedCc);
        }

        foreach (var bccAddress in bccAddresses.Where(address => !string.IsNullOrWhiteSpace(address)))
        {
            if (!EmailValidator.TryParseMailbox(bccAddress, out var parsedBcc))
            {
                throw new InvalidOperationException($"Invalid BCC address(es): {bccAddress}");
            }

            message.Bcc.Add(parsedBcc);
        }

        message.Subject = NormalizeHeaderLine(subject);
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

    private static string NormalizeHeaderLine(string value)
    {
        return value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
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

    private sealed class BatchSmtpSession : IAsyncDisposable
    {
        private readonly Action _onDispose;
        private SmtpClient? _client;
        private bool _disposed;

        public BatchSmtpSession(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public async Task SendAsync(SmtpSettings settings, MimeMessage message, CancellationToken cancellationToken)
        {
            try
            {
                var client = await EnsureConnectedAsync(settings, cancellationToken).ConfigureAwait(false);
                await client.SendAsync(message, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                ResetClient();
                throw;
            }
            catch (SmtpCommandException ex)
            {
                if (_client is { IsConnected: false })
                {
                    ResetClient();
                }

                throw new InvalidOperationException($"SMTP send failed: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                ResetClient();
                throw new InvalidOperationException($"SMTP send failed: {ex.Message}", ex);
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _onDispose();

            var client = _client;
            _client = null;
            if (client is null)
            {
                return;
            }

            try
            {
                if (client.IsConnected)
                {
                    using var disconnectCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    await client.DisconnectAsync(true, disconnectCts.Token).ConfigureAwait(false);
                }
            }
            catch
            {
                // Ignore disconnect errors on batch teardown.
            }
            finally
            {
                client.Dispose();
            }
        }

        private async Task<SmtpClient> EnsureConnectedAsync(SmtpSettings settings, CancellationToken cancellationToken)
        {
            if (_client is { IsConnected: true } existing &&
                (!settings.UseAuthentication || existing.IsAuthenticated))
            {
                return existing;
            }

            ResetClient();
            var client = CreateClient(settings);
            try
            {
                await ConnectAndAuthenticateAsync(client, settings, cancellationToken).ConfigureAwait(false);
                _client = client;
                return client;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        private void ResetClient()
        {
            var client = _client;
            _client = null;
            client?.Dispose();
        }
    }
}
