using CsvMailSender.Models;
using CsvMailSender.Services;

namespace CsvMailSender.Forms;

internal sealed class SettingsTransferWorkflowController
{
    private readonly Form _owner;
    private readonly SettingsTransferService _settingsTransferService = new();
    private readonly SettingsStore _settingsStore;
    private readonly TemplateStore _templateStore;
    private readonly Func<AppSettings> _getSettings;
    private readonly Action<AppSettings> _setSettings;
    private readonly Action _saveTemplateDraftIfNeeded;
    private readonly Action _saveSettings;
    private readonly Action _afterImport;

    public SettingsTransferWorkflowController(
        Form owner,
        SettingsStore settingsStore,
        TemplateStore templateStore,
        Func<AppSettings> getSettings,
        Action<AppSettings> setSettings,
        Action saveTemplateDraftIfNeeded,
        Action saveSettings,
        Action afterImport)
    {
        _owner = owner;
        _settingsStore = settingsStore;
        _templateStore = templateStore;
        _getSettings = getSettings;
        _setSettings = setSettings;
        _saveTemplateDraftIfNeeded = saveTemplateDraftIfNeeded;
        _saveSettings = saveSettings;
        _afterImport = afterImport;
    }

    public void ExportSettings()
    {
        _saveTemplateDraftIfNeeded();
        _saveSettings();

        using var dialog = new SaveFileDialog
        {
            Filter = "Settings Bundle|*.json|All files|*.*",
            FileName = $"CsvMailSender_Settings_{DateTime.Now:yyyyMMdd_HHmmss}.json"
        };

        if (dialog.ShowDialog(_owner) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var templates = _templateStore.LoadAll();
            _settingsTransferService.Export(dialog.FileName, _getSettings(), templates);
            MessageBox.Show(_owner, LocalizationService.T("Settings and templates were exported. SMTP settings were not included."), LocalizationService.T("Export Settings"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(_owner, ex.Message, LocalizationService.T("Export Settings Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void ImportSettings()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Settings Bundle|*.json|All files|*.*"
        };

        if (dialog.ShowDialog(_owner) != DialogResult.OK)
        {
            return;
        }

        if (MessageBox.Show(
                _owner,
                LocalizationService.T("Import settings and templates from the selected file? Current templates and non-SMTP settings will be replaced."),
                LocalizationService.T("Import Settings"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var currentSettings = _getSettings();
            var previewResult = _settingsTransferService.Import(
                dialog.FileName,
                currentSettings.Smtp,
                currentSettings.SmtpProfiles,
                currentSettings.SelectedSmtpProfileName);

            var hasCommonAttachments = previewResult.Templates.Any(template => template.CommonAttachmentPaths.Count > 0) ||
                                       previewResult.Settings.TemplateDrafts.Values.Any(draft => draft.CommonAttachmentPaths.Count > 0);
            var clearCommonAttachments = false;
            if (hasCommonAttachments)
            {
                clearCommonAttachments = MessageBox.Show(
                    _owner,
                    LocalizationService.T("The imported file includes common attachment paths. Clear them for safety? (Choose No to keep the paths)"),
                    LocalizationService.T("Import Settings"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) == DialogResult.Yes;
            }

            var result = clearCommonAttachments
                ? _settingsTransferService.Import(
                    dialog.FileName,
                    currentSettings.Smtp,
                    currentSettings.SmtpProfiles,
                    currentSettings.SelectedSmtpProfileName,
                    clearCommonAttachments: true)
                : previewResult;

            var existingTemplateNames = _templateStore.LoadAll()
                .Select(template => template.Name)
                .ToList();
            var importedNames = result.Templates
                .Select(template => template.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var template in result.Templates)
            {
                _templateStore.Save(template);
            }

            foreach (var oldName in existingTemplateNames.Where(name => !importedNames.Contains(name)))
            {
                _templateStore.Delete(oldName);
            }

            var importedSettings = result.Settings;
            SmtpProfileSettingsService.EnsureInitialized(importedSettings);
            _settingsStore.Save(importedSettings);
            _setSettings(importedSettings);
            _afterImport();

            MessageBox.Show(_owner, LocalizationService.T("Settings and templates were imported. SMTP settings were kept on this PC."), LocalizationService.T("Import Settings"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(_owner, ex.Message, LocalizationService.T("Import Settings Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
