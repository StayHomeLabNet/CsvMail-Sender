using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class TemplateHistoryForm : Form
{
    private readonly TemplateStore _templateStore;
    private readonly string _templateName;
    private readonly TemplateDiffBuilder _diffBuilder = new();
    private readonly MailTemplate? _currentTemplate;
    private readonly DataGridView _dgv = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };
    private readonly TextBox _txtPreview = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false
    };
    private readonly TextBox _txtDiff = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false
    };
    private readonly Button _btnRestore = new() { Text = "Restore Selected" };
    private List<TemplateBackupInfo> _backups = [];

    public MailTemplate? RestoredTemplate { get; private set; }

    public TemplateHistoryForm(TemplateStore templateStore, string templateName)
    {
        _templateStore = templateStore;
        _templateName = templateName;
        _currentTemplate = _templateStore.Load(templateName);

        Text = string.Format(LocalizationService.T("Template History - {0}"), _templateName);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(900, 620);

        BuildUi();
        UiStyle.ApplyFormTheme(this);
        LoadBackups();
    }

    private void BuildUi()
    {
        _dgv.Columns.Add("CreatedAt", "Saved Before");
        _dgv.Columns.Add("FileName", "Backup File");
        _dgv.SelectionChanged += (_, _) => ShowSelectedPreview();

        var previewTabs = new TabControl
        {
            Dock = DockStyle.Fill
        };
        var backupPreviewTab = new TabPage("Backup Preview");
        var diffTab = new TabPage("Current vs Backup");
        backupPreviewTab.Controls.Add(_txtPreview);
        diffTab.Controls.Add(_txtDiff);
        previewTabs.TabPages.Add(backupPreviewTab);
        previewTabs.TabPages.Add(diffTab);

        var contentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        contentLayout.Controls.Add(_dgv, 0, 0);
        contentLayout.Controls.Add(previewTabs, 0, 1);

        var btnClose = new Button { Text = "Close" };
        UiStyle.ApplyButtonStyle(_btnRestore, btnClose);
        _btnRestore.Click += (_, _) => RestoreSelected();
        btnClose.Click += (_, _) => Close();

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            Padding = new Padding(4),
            FlowDirection = FlowDirection.RightToLeft
        };
        buttonPanel.Controls.Add(btnClose);
        buttonPanel.Controls.Add(_btnRestore);

        Controls.Add(contentLayout);
        Controls.Add(buttonPanel);
    }

    private void LoadBackups()
    {
        _backups = _templateStore.LoadBackups(_templateName);
        _dgv.Rows.Clear();

        foreach (var backup in _backups)
        {
            var rowIndex = _dgv.Rows.Add(
                backup.CreatedAt == DateTime.MinValue ? string.Empty : backup.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                Path.GetFileName(backup.FilePath));
            _dgv.Rows[rowIndex].Tag = backup;
        }

        _btnRestore.Enabled = _backups.Count > 0;
        if (_dgv.Rows.Count > 0)
        {
            _dgv.Rows[0].Selected = true;
            ShowSelectedPreview();
        }
        else
        {
            _txtPreview.Text = LocalizationService.T("No backup history for this template yet.");
            _txtDiff.Text = LocalizationService.T("No backup history for this template yet.");
        }
    }

    private void ShowSelectedPreview()
    {
        var backup = GetSelectedBackup();
        if (backup is null)
        {
            _txtPreview.Text = string.Empty;
            _txtDiff.Text = string.Empty;
            return;
        }

        var template = _templateStore.LoadBackup(backup);
        _txtPreview.Text = template is null
            ? LocalizationService.T("Backup file could not be loaded.")
            : BuildPreviewText(template);
        _txtDiff.Text = _diffBuilder.Build(_currentTemplate, template);
    }

    private void RestoreSelected()
    {
        var backup = GetSelectedBackup();
        if (backup is null)
        {
            return;
        }

        var template = _templateStore.LoadBackup(backup);
        if (template is null)
        {
            MessageBox.Show(LocalizationService.T("Backup file could not be loaded."), LocalizationService.T("Template History"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (MessageBox.Show(
                string.Format(LocalizationService.T("Restore backup from {0}?"), backup.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")),
                LocalizationService.T("Template History"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        RestoredTemplate = template;
        DialogResult = DialogResult.OK;
        Close();
    }

    private TemplateBackupInfo? GetSelectedBackup()
    {
        return _dgv.CurrentRow?.Tag as TemplateBackupInfo;
    }

    private static string BuildPreviewText(MailTemplate template)
    {
        var attachments = template.CommonAttachmentPaths.Count == 0
            ? LocalizationService.T("None")
            : string.Join(", ", template.CommonAttachmentPaths);

        return string.Join(Environment.NewLine, [
            $"{LocalizationService.T("Name")}: {template.Name}",
            $"{LocalizationService.T("Subject")}: {template.Subject}",
            $"{LocalizationService.T("Body Format")}: {template.BodyFormat}",
            $"CC: {Display(template.CcAddresses)}",
            $"{LocalizationService.T("CC Column")}: {Display(template.CcColumnName)}",
            $"BCC: {Display(template.BccAddresses)}",
            $"{LocalizationService.T("BCC Column")}: {Display(template.BccColumnName)}",
            $"{LocalizationService.T("Attachment Column")}: {Display(template.AttachmentColumnName)}",
            $"{LocalizationService.T("Common Attachments")}: {attachments}",
            string.Empty,
            template.Body
        ]);
    }

    private static string Display(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? LocalizationService.T("(empty)") : value;
    }
}
