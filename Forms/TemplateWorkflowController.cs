using CsvMailSender.Models;
using CsvMailSender.Services;

namespace CsvMailSender.Forms;

internal sealed class TemplateWorkflowController
{
    private readonly Form _owner;
    private readonly TemplateStore _templateStore;
    private readonly TemplateDraftService _templateDraftService;
    private readonly SettingsStore _settingsStore;
    private readonly Func<AppSettings> _getSettings;
    private readonly ComboBox _templateComboBox;
    private readonly TemplateEditorAdapter _templateEditor;
    private readonly Func<IReadOnlyList<string>> _getCsvHeaders;
    private readonly Func<MailTemplate> _buildTemplateFromEditor;
    private readonly Func<string> _getEditorTemplateName;
    private readonly Action<string> _clearTemplateDraft;
    private readonly Action _saveSettings;
    private readonly Action _markTemplateDraftDirty;
    private readonly Action _clearTemplateDraftDirty;

    private List<MailTemplate> _templates = [];

    public TemplateWorkflowController(
        Form owner,
        TemplateStore templateStore,
        TemplateDraftService templateDraftService,
        SettingsStore settingsStore,
        Func<AppSettings> getSettings,
        ComboBox templateComboBox,
        TemplateEditorAdapter templateEditor,
        Func<IReadOnlyList<string>> getCsvHeaders,
        Func<MailTemplate> buildTemplateFromEditor,
        Func<string> getEditorTemplateName,
        Action<string> clearTemplateDraft,
        Action saveSettings,
        Action markTemplateDraftDirty,
        Action clearTemplateDraftDirty)
    {
        _owner = owner;
        _templateStore = templateStore;
        _templateDraftService = templateDraftService;
        _settingsStore = settingsStore;
        _getSettings = getSettings;
        _templateComboBox = templateComboBox;
        _templateEditor = templateEditor;
        _getCsvHeaders = getCsvHeaders;
        _buildTemplateFromEditor = buildTemplateFromEditor;
        _getEditorTemplateName = getEditorTemplateName;
        _clearTemplateDraft = clearTemplateDraft;
        _saveSettings = saveSettings;
        _markTemplateDraftDirty = markTemplateDraftDirty;
        _clearTemplateDraftDirty = clearTemplateDraftDirty;
    }

    public bool IsLoadingTemplate { get; private set; }
    public string ActiveDraftSlotKey { get; private set; } = TemplateDraftService.NewTemplateDraftSlotKey;

    public MailTemplate? SelectedTemplate => _templateComboBox.SelectedItem as MailTemplate;

    public void RefreshTemplates()
    {
        _templates = _templateStore.LoadAll();
        _templateComboBox.DataSource = null;
        _templateComboBox.DataSource = _templates;
        _templateComboBox.DisplayMember = nameof(MailTemplate.Name);

        if (_templates.Count == 0)
        {
            StartNewTemplate();
            return;
        }

        if (!string.IsNullOrWhiteSpace(_getSettings().LastTemplateName))
        {
            SelectTemplateByName(_getSettings().LastTemplateName);
        }
        else if (_templateComboBox.Items.Count > 0)
        {
            _templateComboBox.SelectedIndex = 0;
        }
    }

    public void LoadSelectedTemplateIntoEditor()
    {
        if (IsLoadingTemplate)
        {
            return;
        }

        if (SelectedTemplate is not { } template)
        {
            return;
        }

        IsLoadingTemplate = true;
        try
        {
            var draftSlotKey = _templateDraftService.GetDraftSlotKey(template.Name);
            var draft = _templateDraftService.GetDraft(_getSettings(), draftSlotKey);
            ActiveDraftSlotKey = draftSlotKey;
            if (draft is not null)
            {
                _templateEditor.ApplyDraft(draft, _getCsvHeaders());
            }
            else
            {
                _templateEditor.ApplyTemplate(template, _getCsvHeaders());
            }
            _getSettings().LastTemplateName = template.Name;
            _settingsStore.Save(_getSettings());
            _clearTemplateDraftDirty();
        }
        finally
        {
            IsLoadingTemplate = false;
        }
    }

    public void StartNewTemplate()
    {
        IsLoadingTemplate = true;
        try
        {
            var draft = _templateDraftService.GetDraft(_getSettings(), TemplateDraftService.NewTemplateDraftSlotKey);
            ActiveDraftSlotKey = TemplateDraftService.NewTemplateDraftSlotKey;
            _templateComboBox.SelectedItem = null;
            _templateEditor.ApplyDraft(draft ?? new TemplateDraftState(), _getCsvHeaders());
            _clearTemplateDraftDirty();
        }
        finally
        {
            IsLoadingTemplate = false;
        }
    }

    public void LoadDuplicatedTemplateIntoEditor(MailTemplate duplicatedTemplate)
    {
        IsLoadingTemplate = true;
        try
        {
            ActiveDraftSlotKey = TemplateDraftService.NewTemplateDraftSlotKey;
            _templateComboBox.SelectedItem = null;
            _templateEditor.ApplyTemplate(duplicatedTemplate, _getCsvHeaders());
            _clearTemplateDraftDirty();
        }
        finally
        {
            IsLoadingTemplate = false;
        }

        _markTemplateDraftDirty();
    }

    public void SaveTemplateFromEditor()
    {
        try
        {
            var template = _buildTemplateFromEditor();
            var originalName = SelectedTemplate?.Name;
            _templateStore.Save(template, originalName);
            _getSettings().LastTemplateName = template.Name;
            _clearTemplateDraft(ActiveDraftSlotKey);
            _clearTemplateDraft(_templateDraftService.GetDraftSlotKey(template.Name));
            ActiveDraftSlotKey = _templateDraftService.GetDraftSlotKey(template.Name);
            _saveSettings();
            RefreshTemplates();
            SelectTemplateByName(template.Name);
        }
        catch (Exception ex)
        {
            MessageBox.Show(_owner, ex.Message, LocalizationService.T("Template Save Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void DeleteCurrentTemplate()
    {
        var currentName = SelectedTemplate?.Name;
        if (string.IsNullOrWhiteSpace(currentName))
        {
            MessageBox.Show(_owner, LocalizationService.T("There is no saved template selected."));
            return;
        }

        if (MessageBox.Show(_owner, string.Format(LocalizationService.T("Delete template '{0}'?"), currentName), LocalizationService.T("Confirm"), MessageBoxButtons.YesNo) != DialogResult.Yes)
        {
            return;
        }

        _templateStore.Delete(currentName);
        if (string.Equals(_getSettings().LastTemplateName, currentName, StringComparison.OrdinalIgnoreCase))
        {
            _getSettings().LastTemplateName = string.Empty;
            _saveSettings();
        }

        _clearTemplateDraft(_templateDraftService.GetDraftSlotKey(currentName));
        RefreshTemplates();
    }

    public void OpenTemplateHistory()
    {
        var templateName = SelectedTemplate?.Name;
        if (string.IsNullOrWhiteSpace(templateName))
        {
            templateName = _getEditorTemplateName().Trim();
        }

        if (string.IsNullOrWhiteSpace(templateName))
        {
            MessageBox.Show(_owner, LocalizationService.T("Please select or name a template first."), LocalizationService.T("Template History"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var form = new TemplateHistoryForm(_templateStore, templateName);
        if (form.ShowDialog(_owner) != DialogResult.OK || form.RestoredTemplate is null)
        {
            return;
        }

        LoadTemplateIntoEditor(form.RestoredTemplate, _templateDraftService.GetDraftSlotKey(form.RestoredTemplate.Name));
        _markTemplateDraftDirty();
        MessageBox.Show(_owner, LocalizationService.T("Backup restored into the editor. Click Save Template to keep it as the current version."), LocalizationService.T("Template History"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void LoadTemplateIntoEditor(MailTemplate template, string draftSlotKey)
    {
        IsLoadingTemplate = true;
        try
        {
            ActiveDraftSlotKey = draftSlotKey;
            SelectTemplateInCombo(template.Name);
            _templateEditor.ApplyTemplate(template, _getCsvHeaders());
            _clearTemplateDraftDirty();
        }
        finally
        {
            IsLoadingTemplate = false;
        }
    }

    public void SelectTemplateByName(string templateName)
    {
        foreach (var item in _templateComboBox.Items)
        {
            if (item is MailTemplate template && string.Equals(template.Name, templateName, StringComparison.OrdinalIgnoreCase))
            {
                _templateComboBox.SelectedItem = item;
                return;
            }
        }

        if (_templateComboBox.Items.Count > 0)
        {
            _templateComboBox.SelectedIndex = 0;
        }
    }

    public void SelectTemplateInCombo(string templateName)
    {
        foreach (var item in _templateComboBox.Items)
        {
            if (item is MailTemplate template && string.Equals(template.Name, templateName, StringComparison.OrdinalIgnoreCase))
            {
                _templateComboBox.SelectedItem = item;
                return;
            }
        }

        _templateComboBox.SelectedItem = null;
    }

    public void RestoreDraftIfAvailable()
    {
        if (_templateDraftService.MigrateLegacyDraftIfNeeded(_getSettings()))
        {
            _settingsStore.Save(_getSettings());
        }

        if (string.IsNullOrWhiteSpace(_getSettings().LastDraftSlotKey))
        {
            return;
        }

        var draft = _templateDraftService.GetDraft(_getSettings(), _getSettings().LastDraftSlotKey);
        if (draft is null)
        {
            return;
        }

        IsLoadingTemplate = true;
        try
        {
            ActiveDraftSlotKey = _getSettings().LastDraftSlotKey;
            SelectTemplateInCombo(draft.Name);
            _templateEditor.ApplyDraft(draft, _getCsvHeaders());
            _clearTemplateDraftDirty();
        }
        finally
        {
            IsLoadingTemplate = false;
        }
    }
}
