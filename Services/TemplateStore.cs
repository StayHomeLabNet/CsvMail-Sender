using System.Text.Json;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed class TemplateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly TemplateFileNamePolicy FileNamePolicy = new();
    private readonly string _templatesDirectory;
    private readonly string _templateBackupsDirectory;

    public TemplateStore()
        : this(AppPaths.TemplatesDirectory, AppPaths.TemplateBackupsDirectory)
    {
    }

    public TemplateStore(string templatesDirectory, string templateBackupsDirectory)
    {
        _templatesDirectory = templatesDirectory;
        _templateBackupsDirectory = templateBackupsDirectory;
        Directory.CreateDirectory(_templatesDirectory);
        Directory.CreateDirectory(_templateBackupsDirectory);
    }

    public List<MailTemplate> LoadAll()
    {
        return Directory.GetFiles(_templatesDirectory, "*.json")
            .Select(LoadFromPath)
            .Where(template => template is not null)
            .Cast<MailTemplate>()
            .OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public void Save(MailTemplate template, string? originalName = null)
    {
        Directory.CreateDirectory(_templatesDirectory);

        var filePath = GetFilePath(template.Name);
        var existingPath = GetExistingFilePath(template.Name);
        var pathsToDeleteAfterSave = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (existingPath is not null)
        {
            BackupExistingTemplate(existingPath, template.Name);
            if (!string.Equals(existingPath, filePath, StringComparison.OrdinalIgnoreCase))
            {
                pathsToDeleteAfterSave.Add(existingPath);
            }
        }

        AtomicFileWriter.WriteAllText(filePath, JsonSerializer.Serialize(template, JsonOptions), System.Text.Encoding.UTF8);

        if (!string.IsNullOrWhiteSpace(originalName) &&
            !string.Equals(originalName, template.Name, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var originalPath in GetCandidateFilePaths(originalName))
            {
                pathsToDeleteAfterSave.Add(originalPath);
            }
        }

        foreach (var pathToDelete in pathsToDeleteAfterSave)
        {
            if (!string.Equals(pathToDelete, filePath, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(pathToDelete))
            {
                File.Delete(pathToDelete);
            }
        }
    }

    public void Delete(string templateName)
    {
        var filePath = GetFilePath(templateName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        var legacyFilePath = GetLegacyFilePath(templateName);
        if (!string.Equals(legacyFilePath, filePath, StringComparison.OrdinalIgnoreCase) &&
            File.Exists(legacyFilePath))
        {
            File.Delete(legacyFilePath);
        }
    }

    public MailTemplate? Load(string templateName)
    {
        var filePath = GetExistingFilePath(templateName);
        if (filePath is null)
        {
            return null;
        }

        return LoadFromPath(filePath);
    }

    private string GetFilePath(string templateName)
    {
        return Path.Combine(_templatesDirectory, $"{FileNamePolicy.GetStorageName(templateName)}.json");
    }

    private string GetLegacyFilePath(string templateName)
    {
        return Path.Combine(_templatesDirectory, $"{FileNamePolicy.GetLegacyName(templateName)}.json");
    }

    private string? GetExistingFilePath(string templateName)
    {
        var filePath = GetFilePath(templateName);
        if (File.Exists(filePath))
        {
            return filePath;
        }

        var legacyFilePath = GetLegacyFilePath(templateName);
        return File.Exists(legacyFilePath) ? legacyFilePath : null;
    }

    private IEnumerable<string> GetCandidateFilePaths(string templateName)
    {
        var filePath = GetFilePath(templateName);
        yield return filePath;

        var legacyFilePath = GetLegacyFilePath(templateName);
        if (!string.Equals(legacyFilePath, filePath, StringComparison.OrdinalIgnoreCase))
        {
            yield return legacyFilePath;
        }
    }

    public List<TemplateBackupInfo> LoadBackups(string templateName)
    {
        Directory.CreateDirectory(_templateBackupsDirectory);
        var storageName = FileNamePolicy.GetStorageName(templateName);
        var legacyName = FileNamePolicy.GetLegacyName(templateName);
        return EnumerateBackupFiles(storageName, legacyName)
            .Select(path => new TemplateBackupInfo
            {
                TemplateName = templateName,
                FilePath = path,
                CreatedAt = ExtractBackupTimestamp(path, storageName, legacyName)
            })
            .OrderByDescending(info => info.CreatedAt)
            .ToList();
    }

    public MailTemplate? LoadBackup(TemplateBackupInfo backup)
    {
        if (!File.Exists(backup.FilePath))
        {
            return null;
        }

        return LoadFromPath(backup.FilePath);
    }

    private void BackupExistingTemplate(string filePath, string templateName)
    {
        Directory.CreateDirectory(_templateBackupsDirectory);
        var storageName = FileNamePolicy.GetStorageName(templateName);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmssfff");
        var baseBackupPath = Path.Combine(_templateBackupsDirectory, $"{storageName}_{timestamp}.json");
        var backupPath = baseBackupPath;
        var suffix = 2;
        while (File.Exists(backupPath))
        {
            backupPath = Path.Combine(_templateBackupsDirectory, $"{storageName}_{timestamp}_{suffix}.json");
            suffix++;
        }

        File.Copy(filePath, backupPath, overwrite: false);
    }

    private IEnumerable<string> EnumerateBackupFiles(string storageName, string legacyName)
    {
        var paths = Directory.GetFiles(_templateBackupsDirectory, $"{storageName}_*.json");
        if (string.Equals(storageName, legacyName, StringComparison.OrdinalIgnoreCase))
        {
            return paths;
        }

        return paths.Concat(Directory.GetFiles(_templateBackupsDirectory, $"{legacyName}_*.json"))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static MailTemplate? LoadFromPath(string filePath)
    {
        try
        {
            return JsonSerializer.Deserialize<MailTemplate>(File.ReadAllText(filePath, System.Text.Encoding.UTF8), JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static DateTime ExtractBackupTimestamp(string path, string storageName, string legacyName)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        var prefix = fileName.StartsWith($"{storageName}_", StringComparison.OrdinalIgnoreCase)
            ? $"{storageName}_"
            : $"{legacyName}_";
        if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return File.GetCreationTime(path);
        }

        var timestamp = fileName[prefix.Length..];
        if (timestamp.Length > 18 && timestamp[18] == '_')
        {
            timestamp = timestamp[..18];
        }

        return DateTime.TryParseExact(timestamp, "yyyyMMdd_HHmmssfff", null, System.Globalization.DateTimeStyles.None, out var parsed)
            ? parsed
            : File.GetCreationTime(path);
    }
}
