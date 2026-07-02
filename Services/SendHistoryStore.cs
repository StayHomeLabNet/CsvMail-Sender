using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed class SendHistoryStore
{
    private readonly string _logsDirectory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public SendHistoryStore()
        : this(AppPaths.LogsDirectory)
    {
    }

    public SendHistoryStore(string logsDirectory)
    {
        _logsDirectory = logsDirectory;
    }

    public List<SendHistoryItem> LoadAll()
    {
        if (!Directory.Exists(_logsDirectory))
        {
            return [];
        }

        var jsonlFiles = Directory.GetFiles(_logsDirectory, "send_log_*.jsonl");
        var csvFiles = Directory.GetFiles(_logsDirectory, "send_log_*.csv");

        return jsonlFiles.Concat(csvFiles)
            .OrderByDescending(File.GetLastWriteTime)
            .SelectMany(LoadFile)
            .OrderByDescending(item => item.Timestamp)
            .ToList();
    }

    public int DeleteItems(IReadOnlyList<SendHistoryItem> items)
    {
        var deletedCount = 0;
        foreach (var group in items
            .Where(item => string.Equals(Path.GetExtension(item.LogFilePath), ".jsonl", StringComparison.OrdinalIgnoreCase))
            .GroupBy(item => item.LogFilePath, StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(group.Key))
            {
                continue;
            }

            var targets = group.Select(CreateDeleteKey).ToHashSet(StringComparer.Ordinal);
            var remainingLines = new List<string>();
            foreach (var line in File.ReadLines(group.Key))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                SendLogJsonRecord? record;
                try
                {
                    record = JsonSerializer.Deserialize<SendLogJsonRecord>(line, JsonOptions);
                }
                catch (JsonException)
                {
                    remainingLines.Add(line);
                    continue;
                }

                if (record is not null && targets.Contains(CreateDeleteKey(record)))
                {
                    deletedCount++;
                    continue;
                }

                remainingLines.Add(line);
            }

            AtomicFileWriter.WriteAllText(
                group.Key,
                string.Join(Environment.NewLine, remainingLines) + (remainingLines.Count > 0 ? Environment.NewLine : string.Empty),
                System.Text.Encoding.UTF8);
        }

        return deletedCount;
    }

    public int DeleteAll()
    {
        if (!Directory.Exists(_logsDirectory))
        {
            return 0;
        }

        var deletedCount = 0;
        foreach (var filePath in Directory.GetFiles(_logsDirectory, "send_log_*.jsonl")
            .Concat(Directory.GetFiles(_logsDirectory, "send_log_*.csv")))
        {
            File.Delete(filePath);
            deletedCount++;
        }

        return deletedCount;
    }

    public int DeleteOlderThan(DateTime cutoff)
    {
        if (!Directory.Exists(_logsDirectory))
        {
            return 0;
        }

        var deletedCount = 0;
        foreach (var filePath in Directory.GetFiles(_logsDirectory, "send_log_*.jsonl")
            .Concat(Directory.GetFiles(_logsDirectory, "send_log_*.csv")))
        {
            if (File.GetLastWriteTime(filePath) >= cutoff)
            {
                continue;
            }

            File.Delete(filePath);
            deletedCount++;
        }

        return deletedCount;
    }

    private static IEnumerable<SendHistoryItem> LoadFile(string filePath)
    {
        return string.Equals(Path.GetExtension(filePath), ".jsonl", StringComparison.OrdinalIgnoreCase)
            ? LoadJsonLinesFile(filePath)
            : LoadCsvFile(filePath);
    }

    private static IEnumerable<SendHistoryItem> LoadJsonLinesFile(string filePath)
    {
        foreach (var line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            SendLogJsonRecord? record;
            try
            {
                record = JsonSerializer.Deserialize<SendLogJsonRecord>(line, JsonOptions);
            }
            catch (JsonException)
            {
                continue;
            }

            if (record is null)
            {
                continue;
            }

            yield return new SendHistoryItem
            {
                LogFilePath = filePath,
                Timestamp = record.Timestamp,
                RowNumber = record.RowNumber,
                ToAddress = record.ToAddress,
                CcAddresses = record.CcAddresses,
                BccAddresses = record.BccAddresses,
                Subject = record.Subject,
                CampaignInfo = record.CampaignInfo ?? new SendCampaignInfo(),
                BodyFormat = record.BodyFormat,
                Body = record.Body,
                BodyRedacted = record.BodyRedacted,
                AttachmentPaths = record.AttachmentPaths,
                AttachmentPathsRedacted = record.AttachmentPathsRedacted,
                Status = record.Status,
                ErrorMessage = record.ErrorMessage
            };
        }
    }

    private static IEnumerable<SendHistoryItem> LoadCsvFile(string filePath)
    {
        var records = ReadCsvRecords(filePath).ToList();
        if (records.Count <= 1)
        {
            yield break;
        }

        var headers = ParseCsvLine(records[0]);
        var headerMap = headers
            .Select((header, index) => new { Header = header, Index = index })
            .ToDictionary(item => item.Header, item => item.Index, StringComparer.OrdinalIgnoreCase);

        for (var i = 1; i < records.Count; i++)
        {
            var values = ParseCsvLine(records[i]);
            if (values.Count == 0)
            {
                continue;
            }

            yield return new SendHistoryItem
            {
                LogFilePath = filePath,
                Timestamp = ParseDate(GetValue(values, headerMap, "Timestamp")),
                RowNumber = ParseInt(GetValue(values, headerMap, "Row")),
                ToAddress = GetValue(values, headerMap, "To"),
                CcAddresses = SplitList(GetValue(values, headerMap, "CC")),
                BccAddresses = SplitList(GetValue(values, headerMap, "BCC")),
                Subject = GetValue(values, headerMap, "Subject"),
                CampaignInfo = new SendCampaignInfo(),
                BodyFormat = ParseBodyFormat(GetValue(values, headerMap, "BodyFormat")),
                Body = GetValue(values, headerMap, "Body"),
                BodyRedacted = string.IsNullOrWhiteSpace(GetValue(values, headerMap, "Body")),
                AttachmentPaths = SplitList(GetValue(values, headerMap, "Attachments")),
                Status = ParseStatus(GetValue(values, headerMap, "Status")),
                ErrorMessage = GetValue(values, headerMap, "Error")
            };
        }
    }

    private static IEnumerable<string> ReadCsvRecords(string filePath)
    {
        using var reader = new StreamReader(filePath);
        var record = new StringWriter(CultureInfo.InvariantCulture);
        while (reader.ReadLine() is { } line)
        {
            if (record.GetStringBuilder().Length > 0)
            {
                record.WriteLine();
            }

            record.Write(line);
            if (HasClosedQuotes(record.ToString()))
            {
                yield return record.ToString();
                record.GetStringBuilder().Clear();
            }
        }

        if (record.GetStringBuilder().Length > 0)
        {
            yield return record.ToString();
        }
    }

    private static bool HasClosedQuotes(string value)
    {
        var inQuotes = false;
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '"')
            {
                continue;
            }

            if (inQuotes && i + 1 < value.Length && value[i + 1] == '"')
            {
                i++;
                continue;
            }

            inQuotes = !inQuotes;
        }

        return !inQuotes;
    }

    private static string GetValue(IReadOnlyList<string> values, IReadOnlyDictionary<string, int> headerMap, string header)
    {
        return headerMap.TryGetValue(header, out var index) && index >= 0 && index < values.Count
            ? values[index]
            : string.Empty;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var current = new StringWriter(CultureInfo.InvariantCulture);
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Write('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                values.Add(current.ToString());
                current.GetStringBuilder().Clear();
            }
            else
            {
                current.Write(ch);
            }
        }

        values.Add(current.ToString());
        return values;
    }

    private static DateTime ParseDate(string value)
    {
        return DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.None, out var result)
            ? result
            : DateTime.MinValue;
    }

    private static int ParseInt(string value)
    {
        return int.TryParse(value, out var result) ? result : 0;
    }

    private static MailBodyFormat ParseBodyFormat(string value)
    {
        return Enum.TryParse<MailBodyFormat>(value, true, out var result) ? result : MailBodyFormat.Text;
    }

    private static MailSendStatus ParseStatus(string value)
    {
        return Enum.TryParse<MailSendStatus>(value, true, out var result) ? result : MailSendStatus.Failed;
    }

    private static List<string> SplitList(string value)
    {
        return value
            .Split([';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    private static string CreateDeleteKey(SendHistoryItem item)
    {
        return string.Join('\u001f', item.Timestamp.Ticks, item.RowNumber, item.ToAddress, item.Subject);
    }

    private static string CreateDeleteKey(SendLogJsonRecord record)
    {
        return string.Join('\u001f', record.Timestamp.Ticks, record.RowNumber, record.ToAddress, record.Subject);
    }

    private sealed class SendLogJsonRecord
    {
        public DateTime Timestamp { get; set; }
        public int RowNumber { get; set; }
        public string ToAddress { get; set; } = string.Empty;
        public List<string> CcAddresses { get; set; } = [];
        public List<string> BccAddresses { get; set; } = [];
        public string Subject { get; set; } = string.Empty;
        public SendCampaignInfo? CampaignInfo { get; set; }
        public MailBodyFormat BodyFormat { get; set; } = MailBodyFormat.Text;
        public string Body { get; set; } = string.Empty;
        public bool BodyRedacted { get; set; }
        public List<string> AttachmentPaths { get; set; } = [];
        public bool AttachmentPathsRedacted { get; set; }
        public MailSendStatus Status { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }
}
