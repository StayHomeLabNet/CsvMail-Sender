using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class TemplateAttachmentResolver
{
    public List<string> ResolveAttachmentPaths(CsvRowData row, MailTemplate template)
    {
        return ResolveAttachments(row, template).AttachmentPaths;
    }

    public ResolvedTemplateAttachments ResolveAttachments(CsvRowData row, MailTemplate template)
    {
        var attachmentPaths = new List<string>();
        var unsafePaths = new List<string>();

        attachmentPaths.AddRange(
            (template.CommonAttachmentPaths ?? [])
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim()));

        if (!string.IsNullOrWhiteSpace(template.AttachmentColumnName) &&
            row.Values.TryGetValue(template.AttachmentColumnName, out var rawValue) &&
            !string.IsNullOrWhiteSpace(rawValue))
        {
            foreach (var rawPath in SplitAttachmentPaths(rawValue))
            {
                if (TryResolveSafeCsvAttachmentPath(row.SourceFilePath, rawPath, out var resolvedPath))
                {
                    attachmentPaths.Add(resolvedPath);
                }
                else
                {
                    unsafePaths.Add(rawPath);
                }
            }
        }

        return new ResolvedTemplateAttachments(
            attachmentPaths.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            unsafePaths.Distinct(StringComparer.OrdinalIgnoreCase).ToList());
    }

    public static IEnumerable<string> SplitAttachmentPaths(string rawValue)
    {
        return rawValue
            .Split([';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(path => !string.IsNullOrWhiteSpace(path));
    }

    public static bool TryResolveSafeCsvAttachmentPath(string sourceFilePath, string rawAttachmentPath, out string resolvedPath)
    {
        resolvedPath = string.Empty;
        if (string.IsNullOrWhiteSpace(rawAttachmentPath))
        {
            return false;
        }

        var trimmed = rawAttachmentPath.Trim();
        if (IsUncPath(trimmed))
        {
            return false;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath))
            {
                if (ContainsParentDirectoryTraversal(trimmed))
                {
                    return false;
                }

                resolvedPath = Path.GetFullPath(trimmed);
                return !IsUncPath(resolvedPath);
            }

            var sourceDirectory = Path.GetDirectoryName(Path.GetFullPath(sourceFilePath));
            if (string.IsNullOrWhiteSpace(sourceDirectory))
            {
                return false;
            }

            var candidatePath = Path.IsPathRooted(trimmed)
                ? Path.GetFullPath(trimmed)
                : Path.GetFullPath(Path.Combine(sourceDirectory, trimmed));

            if (IsUncPath(candidatePath) || !IsPathWithinDirectory(candidatePath, sourceDirectory))
            {
                return false;
            }

            resolvedPath = candidatePath;
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    public static bool IsUncPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var trimmed = path.Trim();
        return trimmed.StartsWith(@"\\", StringComparison.Ordinal) ||
               trimmed.StartsWith("//", StringComparison.Ordinal) ||
               (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && uri.IsUnc);
    }

    private static bool ContainsParentDirectoryTraversal(string path)
    {
        var segments = path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        return segments.Any(segment => segment == "..");
    }

    private static bool IsPathWithinDirectory(string fullPath, string baseDirectory)
    {
        var normalizedBase = Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory)) + Path.DirectorySeparatorChar;
        var normalizedTarget = Path.GetFullPath(fullPath);
        return normalizedTarget.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase);
    }
}

internal sealed record ResolvedTemplateAttachments(
    List<string> AttachmentPaths,
    List<string> UnsafeAttachmentPaths);
