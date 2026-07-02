using System.Text;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class TemplateDiffBuilder
{
    public string Build(MailTemplate? currentTemplate, MailTemplate? backupTemplate)
    {
        if (backupTemplate is null)
        {
            return "Backup file could not be loaded.";
        }

        if (currentTemplate is null)
        {
            return "Current template could not be loaded, so only the backup is available for review.";
        }

        var sections = new List<string>
        {
            BuildValueSection("Subject", currentTemplate.Subject, backupTemplate.Subject),
            BuildValueSection("Body Format", currentTemplate.BodyFormat.ToString(), backupTemplate.BodyFormat.ToString()),
            BuildValueSection("CC", currentTemplate.CcAddresses, backupTemplate.CcAddresses),
            BuildValueSection("CC Column", currentTemplate.CcColumnName, backupTemplate.CcColumnName),
            BuildValueSection("BCC", currentTemplate.BccAddresses, backupTemplate.BccAddresses),
            BuildValueSection("BCC Column", currentTemplate.BccColumnName, backupTemplate.BccColumnName),
            BuildValueSection("Attachment Column", currentTemplate.AttachmentColumnName, backupTemplate.AttachmentColumnName),
            BuildValueSection(
                "Common Attachments",
                JoinList(currentTemplate.CommonAttachmentPaths),
                JoinList(backupTemplate.CommonAttachmentPaths)),
            BuildValueSection(
                "Required Tags",
                JoinList(currentTemplate.RequiredTags),
                JoinList(backupTemplate.RequiredTags)),
            BuildValueSection("Body", currentTemplate.Body, backupTemplate.Body, multiline: true)
        };

        return string.Join(Environment.NewLine + Environment.NewLine, sections);
    }

    private static string BuildValueSection(string title, string currentValue, string backupValue, bool multiline = false)
    {
        var normalizedCurrent = Normalize(currentValue);
        var normalizedBackup = Normalize(backupValue);
        var status = string.Equals(normalizedCurrent, normalizedBackup, StringComparison.Ordinal)
            ? "No Change"
            : "Changed";

        var builder = new StringBuilder();
        builder.AppendLine($"[{status}] {title}");
        if (multiline)
        {
            builder.AppendLine("Current:");
            builder.AppendLine(IndentBlock(Display(normalizedCurrent)));
            builder.AppendLine("Backup:");
            builder.Append(IndentBlock(Display(normalizedBackup)));
        }
        else
        {
            builder.AppendLine($"Current: {Display(normalizedCurrent)}");
            builder.Append($"Backup: {Display(normalizedBackup)}");
        }

        return builder.ToString();
    }

    private static string JoinList(IEnumerable<string>? values)
    {
        var items = (values ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToArray();
        return items.Length == 0 ? string.Empty : string.Join(", ", items);
    }

    private static string Normalize(string? value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Trim();
    }

    private static string Display(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "(empty)" : value;
    }

    private static string IndentBlock(string value)
    {
        return string.Join(
            Environment.NewLine,
            value.Replace("\r\n", "\n").Split('\n').Select(line => $"  {line}"));
    }
}
