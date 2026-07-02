using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public class SendLogWriter
{
    private readonly SendLogOptions _options;
    private readonly SendLogRetentionService _retentionService;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public SendLogWriter()
        : this(new SendLogOptions())
    {
    }

    public SendLogWriter(SendLogOptions options)
        : this(options, new SendLogRetentionService())
    {
    }

    internal SendLogWriter(SendLogOptions options, SendLogRetentionService retentionService)
    {
        _options = options;
        _retentionService = retentionService;
    }

    public virtual string CreateLogFilePath()
    {
        Directory.CreateDirectory(AppPaths.LogsDirectory);
        _retentionService.DeleteOldLogsIfEnabled(_options, DateTime.Now);
        return Path.Combine(AppPaths.LogsDirectory, $"send_log_{DateTime.Now:yyyyMMdd_HHmmssfff}_{Guid.NewGuid():N}.jsonl");
    }

    public virtual void WriteHeader(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
    }

    public virtual void Append(string filePath, SendLogEntry entry, GeneratedMail mail)
    {
        var record = new SendLogJsonRecord
        {
            Timestamp = entry.Timestamp,
            RowNumber = entry.RowNumber,
            ToAddress = entry.ToAddress,
            CcAddresses = mail.CcAddresses,
            BccAddresses = _options.SaveBcc ? mail.BccAddresses : [],
            Subject = entry.Subject,
            CampaignInfo = entry.CampaignInfo,
            BodyFormat = mail.BodyFormat,
            Body = _options.SaveBody ? mail.Body : string.Empty,
            BodyRedacted = !_options.SaveBody,
            AttachmentPaths = GetAttachmentLogValues(mail.AttachmentPaths),
            AttachmentPathsRedacted = !_options.SaveAttachmentPaths && mail.AttachmentPaths.Count > 0,
            Status = entry.Status,
            ErrorMessage = entry.ErrorMessage
        };

        File.AppendAllText(filePath, JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine, Encoding.UTF8);
    }

    private List<string> GetAttachmentLogValues(IReadOnlyList<string> attachmentPaths)
    {
        if (_options.SaveAttachmentPaths)
        {
            return attachmentPaths.ToList();
        }

        if (!_options.SaveAttachmentFileNames)
        {
            return [];
        }

        return attachmentPaths
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToList();
    }

    private sealed class SendLogJsonRecord
    {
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
    }
}
