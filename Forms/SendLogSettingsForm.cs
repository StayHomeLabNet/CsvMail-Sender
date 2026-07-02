using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class SendLogSettingsForm : Form
{
    private readonly CheckBox _chkSaveBody = new()
    {
        Text = "Save mail body in send history",
        AutoSize = true
    };

    private readonly CheckBox _chkSaveBcc = new()
    {
        Text = "Save BCC addresses in send history",
        AutoSize = true
    };

    private readonly CheckBox _chkSaveAttachmentPaths = new()
    {
        Text = "Save full attachment paths",
        AutoSize = true
    };

    private readonly CheckBox _chkSaveAttachmentFileNames = new()
    {
        Text = "Save attachment file names when full paths are off",
        AutoSize = true
    };

    private readonly CheckBox _chkAutoDeleteOldLogs = new()
    {
        Text = "Automatically delete old send logs",
        AutoSize = true
    };

    private readonly NumericUpDown _numRetentionDays = new()
    {
        Minimum = 1,
        Maximum = 3650,
        Value = 90,
        Width = 90
    };

    public SendLogSettingsForm(SendLogOptions options)
    {
        ResultOptions = CloneOptions(options);

        Text = "Send Log Settings";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 370);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _chkSaveBody.Checked = options.SaveBody;
        _chkSaveBcc.Checked = options.SaveBcc;
        _chkSaveAttachmentPaths.Checked = options.SaveAttachmentPaths;
        _chkSaveAttachmentFileNames.Checked = options.SaveAttachmentFileNames;
        _chkAutoDeleteOldLogs.Checked = options.AutoDeleteOldLogs;
        _numRetentionDays.Value = Math.Clamp(options.RetentionDays, 1, 3650);
        _chkSaveAttachmentPaths.CheckedChanged += (_, _) => UpdateAttachmentControlState();
        _chkAutoDeleteOldLogs.CheckedChanged += (_, _) => UpdateRetentionControlState();
        UiStyle.ApplyNumericStyle(_numRetentionDays);

        var warning = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(520, 0),
            ForeColor = UiStyle.Warning,
            Text = LocalizationService.T("For privacy, mail bodies, BCC addresses, and full attachment paths are not saved by default. History rows without enough content cannot be resent.")
        };

        var optionsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            Padding = new Padding(12)
        };
        optionsPanel.Controls.Add(warning);
        optionsPanel.Controls.Add(_chkSaveBody);
        optionsPanel.Controls.Add(_chkSaveBcc);
        optionsPanel.Controls.Add(_chkSaveAttachmentPaths);
        optionsPanel.Controls.Add(_chkSaveAttachmentFileNames);
        optionsPanel.Controls.Add(_chkAutoDeleteOldLogs);
        optionsPanel.Controls.Add(BuildRetentionPanel());

        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var btnSave = new Button { Text = "Save" };
        UiStyle.ApplyButtonStyle(btnCancel, btnSave);
        btnSave.Click += (_, _) => SaveAndClose();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 74,
            Padding = new Padding(8, 8, 8, 28)
        };
        buttons.Controls.Add(btnCancel);
        buttons.Controls.Add(btnSave);

        Controls.Add(optionsPanel);
        Controls.Add(buttons);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        LocalizationService.Apply(this);
        UiStyle.ApplyFormTheme(this);
        UpdateAttachmentControlState();
        UpdateRetentionControlState();
    }

    public SendLogOptions ResultOptions { get; private set; }

    private void UpdateAttachmentControlState()
    {
        _chkSaveAttachmentFileNames.Enabled = !_chkSaveAttachmentPaths.Checked;
    }

    private Control BuildRetentionPanel()
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            Margin = new Padding(18, 0, 0, 0)
        };
        panel.Controls.Add(new Label { Text = "Retention days", AutoSize = true, Padding = new Padding(0, 5, 6, 0) });
        panel.Controls.Add(_numRetentionDays);
        return panel;
    }

    private void UpdateRetentionControlState()
    {
        _numRetentionDays.Enabled = _chkAutoDeleteOldLogs.Checked;
    }

    private void SaveAndClose()
    {
        ResultOptions = new SendLogOptions
        {
            SaveBody = _chkSaveBody.Checked,
            SaveBcc = _chkSaveBcc.Checked,
            SaveAttachmentPaths = _chkSaveAttachmentPaths.Checked,
            SaveAttachmentFileNames = _chkSaveAttachmentFileNames.Checked,
            AutoDeleteOldLogs = _chkAutoDeleteOldLogs.Checked,
            RetentionDays = (int)_numRetentionDays.Value
        };

        DialogResult = DialogResult.OK;
        Close();
    }

    private static SendLogOptions CloneOptions(SendLogOptions options)
    {
        return new SendLogOptions
        {
            SaveBody = options.SaveBody,
            SaveBcc = options.SaveBcc,
            SaveAttachmentPaths = options.SaveAttachmentPaths,
            SaveAttachmentFileNames = options.SaveAttachmentFileNames,
            AutoDeleteOldLogs = options.AutoDeleteOldLogs,
            RetentionDays = options.RetentionDays
        };
    }
}
