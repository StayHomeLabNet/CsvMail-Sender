using System.Text.Json;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class SettingsTransferService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public void Export(string filePath, AppSettings settings, IReadOnlyList<MailTemplate> templates)
    {
        var bundle = new SettingsTransferBundle
        {
            Version = 1,
            ExportedAt = DateTime.Now,
            Settings = CreatePortableSettings(settings),
            Templates = templates
                .Select(pair => CloneTemplate(pair, stripUncAttachments: false))
                .ToList()
        };

        AtomicFileWriter.WriteAllText(filePath, JsonSerializer.Serialize(bundle, JsonOptions), System.Text.Encoding.UTF8);
    }

    public SettingsTransferImportResult Import(
        string filePath,
        SmtpSettings currentSmtp,
        IReadOnlyList<SmtpProfile> currentSmtpProfiles,
        string currentSelectedSmtpProfileName,
        bool clearCommonAttachments = false)
    {
        var json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
        var bundle = JsonSerializer.Deserialize<SettingsTransferBundle>(json, JsonOptions)
            ?? throw new InvalidOperationException("The selected file could not be read.");

        var importedTemplates = new List<MailTemplate>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var sourceTemplate in bundle.Templates ?? [])
        {
            if (sourceTemplate is null || string.IsNullOrWhiteSpace(sourceTemplate.Name))
            {
                throw new InvalidOperationException("Imported template bundle contains a template with an empty name.");
            }

            var cloned = CloneTemplate(sourceTemplate, stripUncAttachments: true);
            cloned.Name = cloned.Name.Trim();
            if (clearCommonAttachments)
            {
                cloned.CommonAttachmentPaths = [];
            }

            if (!seenNames.Add(cloned.Name))
            {
                throw new InvalidOperationException($"Imported template bundle contains duplicate template name '{cloned.Name}'.");
            }

            importedTemplates.Add(cloned);
        }

        var importedSettings = bundle.Settings ?? new AppSettings();
        importedSettings.LastCsvPath = SanitizeImportedPath(importedSettings.LastCsvPath);
        importedSettings.Smtp = currentSmtp;
        importedSettings.SmtpProfiles = currentSmtpProfiles.Select(CloneSmtpProfile).ToList();
        importedSettings.SelectedSmtpProfileName = currentSelectedSmtpProfileName;
        importedSettings.SendRate ??= new SendRateOptions();
        importedSettings.SendLog ??= new SendLogOptions();
        importedSettings.TemplateDrafts = (importedSettings.TemplateDrafts ?? [])
            .Where(pair => pair.Value is not null)
            .ToDictionary(
                pair => pair.Key,
                pair => SanitizeImportedDraft(pair.Value, clearCommonAttachments));
        importedSettings.CsvLoadProfiles = (importedSettings.CsvLoadProfiles ?? [])
            .Where(profile => profile is not null && !string.IsNullOrWhiteSpace(profile.Name))
            .Select(SanitizeImportedCsvProfile)
            .ToList();

        return new SettingsTransferImportResult(importedSettings, importedTemplates);
    }

    private static string SanitizeImportedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var trimmed = path.Trim();
        return TemplateAttachmentResolver.IsUncPath(trimmed) ? string.Empty : trimmed;
    }

    private static CsvLoadProfile SanitizeImportedCsvProfile(CsvLoadProfile source)
    {
        var cloned = CloneCsvLoadProfile(source);
        cloned.CsvPath = SanitizeImportedPath(cloned.CsvPath);
        if (string.IsNullOrEmpty(cloned.CsvPath))
        {
            cloned.WatchFolder = false;
        }

        return cloned;
    }

    private static TemplateDraftState SanitizeImportedDraft(TemplateDraftState source, bool clearCommonAttachments)
    {
        var cloned = CloneDraft(source);
        cloned.CommonAttachmentPaths = clearCommonAttachments
            ? []
            : cloned.CommonAttachmentPaths
                .Where(path => !TemplateAttachmentResolver.IsUncPath(path))
                .ToList();
        return cloned;
    }

    private static AppSettings CreatePortableSettings(AppSettings source)
    {
        return new AppSettings
        {
            LastCsvPath = source.LastCsvPath,
            LastTemplateName = source.LastTemplateName,
            Language = source.Language,
            UiMode = source.UiMode,
            DelimiterMode = source.DelimiterMode,
            EmailColumnName = source.EmailColumnName,
            CsvLoadProfiles = (source.CsvLoadProfiles ?? []).Select(CloneCsvLoadProfile).ToList(),
            SelectedCsvLoadProfileName = source.SelectedCsvLoadProfileName,
            SendIntervalSeconds = source.SendIntervalSeconds,
            SendRate = CloneSendRate(source.SendRate),
            SendLog = CloneSendLog(source.SendLog),
            SendErrorMode = source.SendErrorMode,
            LastDraftSlotKey = source.LastDraftSlotKey,
            DraftTemplateName = source.DraftTemplateName,
            DraftTemplateSubject = source.DraftTemplateSubject,
            DraftTemplateBody = source.DraftTemplateBody,
            TemplateDrafts = (source.TemplateDrafts ?? []).ToDictionary(
                pair => pair.Key,
                pair => CloneDraft(pair.Value)),
            SmtpProfiles = [],
            SelectedSmtpProfileName = string.Empty,
            Smtp = new SmtpSettings(),
            CheckUpdatesOnStartup = source.CheckUpdatesOnStartup,
            AutoUpdateEnabled = source.AutoUpdateEnabled,
            UpdateCheckIntervalHours = source.UpdateCheckIntervalHours,
            SkippedUpdateVersion = source.SkippedUpdateVersion
        };
    }

    private static MailTemplate CloneTemplate(MailTemplate source, bool stripUncAttachments)
    {
        return new MailTemplate
        {
            Name = source.Name,
            Subject = source.Subject,
            Body = source.Body,
            BodyFormat = source.BodyFormat,
            CcAddresses = source.CcAddresses,
            BccAddresses = source.BccAddresses,
            CcColumnName = source.CcColumnName,
            BccColumnName = source.BccColumnName,
            AttachmentColumnName = source.AttachmentColumnName,
            CommonAttachmentPaths = (source.CommonAttachmentPaths ?? [])
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim())
                .Where(path => !stripUncAttachments || !TemplateAttachmentResolver.IsUncPath(path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            RequiredTags = CloneRequiredTags(source.RequiredTags)
        };
    }

    private static TemplateDraftState CloneDraft(TemplateDraftState source)
    {
        return new TemplateDraftState
        {
            Name = source.Name,
            Subject = source.Subject,
            Body = source.Body,
            BodyFormat = source.BodyFormat,
            CcAddresses = source.CcAddresses,
            BccAddresses = source.BccAddresses,
            CcColumnName = source.CcColumnName,
            BccColumnName = source.BccColumnName,
            AttachmentColumnName = source.AttachmentColumnName,
            CommonAttachmentPaths = (source.CommonAttachmentPaths ?? [])
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            RequiredTags = CloneRequiredTags(source.RequiredTags)
        };
    }

    private static List<string> CloneRequiredTags(IEnumerable<string>? tags)
    {
        return (tags ?? [])
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static CsvLoadProfile CloneCsvLoadProfile(CsvLoadProfile source)
    {
        return new CsvLoadProfile
        {
            Name = source.Name,
            CsvPath = source.CsvPath,
            DelimiterMode = source.DelimiterMode,
            EmailColumnName = source.EmailColumnName,
            TemplateName = source.TemplateName,
            WatchFolder = source.WatchFolder,
            SendIntervalSeconds = source.SendIntervalSeconds,
            MaxPerMinute = source.MaxPerMinute,
            SameDomainWaitSeconds = source.SameDomainWaitSeconds
        };
    }

    private static SendRateOptions CloneSendRate(SendRateOptions? source)
    {
        return new SendRateOptions
        {
            MaxPerMinute = source?.MaxPerMinute ?? 0,
            SameDomainWaitSeconds = source?.SameDomainWaitSeconds ?? 0
        };
    }

    private static SendLogOptions CloneSendLog(SendLogOptions? source)
    {
        return new SendLogOptions
        {
            SaveBody = source?.SaveBody ?? false,
            SaveBcc = source?.SaveBcc ?? false,
            SaveAttachmentPaths = source?.SaveAttachmentPaths ?? false,
            SaveAttachmentFileNames = source?.SaveAttachmentFileNames ?? true,
            AutoDeleteOldLogs = source?.AutoDeleteOldLogs ?? true,
            RetentionDays = source?.RetentionDays > 0 ? source.RetentionDays : 90
        };
    }

    private static SmtpProfile CloneSmtpProfile(SmtpProfile source)
    {
        return new SmtpProfile
        {
            Name = source.Name,
            Settings = CloneSmtpSettings(source.Settings)
        };
    }

    private static SmtpSettings CloneSmtpSettings(SmtpSettings source)
    {
        return new SmtpSettings
        {
            Host = source.Host,
            Port = source.Port,
            EncryptionMode = source.EncryptionMode,
            AllowInvalidServerCertificate = source.AllowInvalidServerCertificate,
            UseAuthentication = source.UseAuthentication,
            UserName = source.UserName,
            PasswordEncrypted = source.PasswordEncrypted,
            FromAddress = source.FromAddress,
            FromName = source.FromName,
            TestToAddress = source.TestToAddress
        };
    }
}

public sealed class SettingsTransferImportResult
{
    public SettingsTransferImportResult(AppSettings settings, IReadOnlyList<MailTemplate> templates)
    {
        Settings = settings;
        Templates = templates;
    }

    public AppSettings Settings { get; }
    public IReadOnlyList<MailTemplate> Templates { get; }
}

public sealed class SettingsTransferBundle
{
    public int Version { get; set; }
    public DateTime ExportedAt { get; set; }
    public AppSettings? Settings { get; set; }
    public List<MailTemplate>? Templates { get; set; }
}
