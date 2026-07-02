using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class TemplateAttachmentResolver
{
    public List<string> ResolveAttachmentPaths(CsvRowData row, MailTemplate template)
    {
        var attachmentPaths = new List<string>();
        attachmentPaths.AddRange(template.CommonAttachmentPaths.Where(path => !string.IsNullOrWhiteSpace(path)).Select(path => path.Trim()));

        if (!string.IsNullOrWhiteSpace(template.AttachmentColumnName) &&
            row.Values.TryGetValue(template.AttachmentColumnName, out var rawValue) &&
            !string.IsNullOrWhiteSpace(rawValue))
        {
            attachmentPaths.AddRange(SplitAttachmentPaths(rawValue).Select(path => ResolvePath(row.SourceFilePath, path)));
        }

        return attachmentPaths
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> SplitAttachmentPaths(string rawValue)
    {
        return rawValue
            .Split([';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(path => !string.IsNullOrWhiteSpace(path));
    }

    private static string ResolvePath(string sourceFilePath, string attachmentPath)
    {
        if (Path.IsPathRooted(attachmentPath) || string.IsNullOrWhiteSpace(sourceFilePath))
        {
            return attachmentPath;
        }

        var sourceDirectory = Path.GetDirectoryName(sourceFilePath);
        return string.IsNullOrWhiteSpace(sourceDirectory)
            ? attachmentPath
            : Path.GetFullPath(Path.Combine(sourceDirectory, attachmentPath));
    }
}
