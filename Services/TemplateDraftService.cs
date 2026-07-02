using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class TemplateDraftService
{
    public const string NewTemplateDraftSlotKey = "__new__";

    public string GetDraftSlotKey(string? templateName)
    {
        return string.IsNullOrWhiteSpace(templateName)
            ? NewTemplateDraftSlotKey
            : templateName.Trim().ToUpperInvariant();
    }

    public TemplateDraftState? GetDraft(AppSettings settings, string draftSlotKey)
    {
        return settings.TemplateDrafts.TryGetValue(draftSlotKey, out var draft) ? draft : null;
    }

    public void SaveDraft(
        AppSettings settings,
        string activeDraftSlotKey,
        TemplateDraftState draft,
        string legacyTemplateName,
        string legacyTemplateSubject,
        string legacyTemplateBody)
    {
        settings.TemplateDrafts[activeDraftSlotKey] = draft;
        settings.LastDraftSlotKey = activeDraftSlotKey;

        // Keep the legacy single-draft fields populated for compatibility with older settings files.
        settings.DraftTemplateName = legacyTemplateName;
        settings.DraftTemplateSubject = legacyTemplateSubject;
        settings.DraftTemplateBody = legacyTemplateBody;
    }

    public void ClearDraft(AppSettings settings, string draftSlotKey)
    {
        settings.TemplateDrafts.Remove(draftSlotKey);
        if (string.Equals(settings.LastDraftSlotKey, draftSlotKey, StringComparison.Ordinal))
        {
            settings.LastDraftSlotKey = string.Empty;
        }

        if (string.Equals(draftSlotKey, NewTemplateDraftSlotKey, StringComparison.Ordinal) ||
            string.Equals(draftSlotKey, GetDraftSlotKey(settings.DraftTemplateName), StringComparison.Ordinal))
        {
            settings.DraftTemplateName = string.Empty;
            settings.DraftTemplateSubject = string.Empty;
            settings.DraftTemplateBody = string.Empty;
        }
    }

    public bool MigrateLegacyDraftIfNeeded(AppSettings settings)
    {
        if (settings.TemplateDrafts.Count > 0 ||
            (string.IsNullOrEmpty(settings.DraftTemplateName) &&
             string.IsNullOrEmpty(settings.DraftTemplateSubject) &&
             string.IsNullOrEmpty(settings.DraftTemplateBody)))
        {
            return false;
        }

        var draftSlotKey = GetDraftSlotKey(settings.DraftTemplateName);
        settings.TemplateDrafts[draftSlotKey] = new TemplateDraftState
        {
            Name = settings.DraftTemplateName,
            Subject = settings.DraftTemplateSubject,
            Body = settings.DraftTemplateBody,
            BodyFormat = MailBodyFormat.Text,
            CcAddresses = string.Empty,
            BccAddresses = string.Empty,
            CcColumnName = string.Empty,
            BccColumnName = string.Empty,
            AttachmentColumnName = string.Empty,
            CommonAttachmentPaths = [],
            RequiredTags = []
        };
        settings.LastDraftSlotKey = draftSlotKey;
        return true;
    }
}
