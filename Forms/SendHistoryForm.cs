using CsvMailSender.Controls;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class SendHistoryForm : Form
{
    private readonly SmtpSettings _smtpSettings;
    private readonly int _intervalSeconds;
    private readonly SendRateOptions _rateOptions;
    private readonly SendErrorMode _errorMode;
    private readonly SendLogOptions _logOptions;
    private readonly SendHistoryStore _historyStore = new();
    private List<SendHistoryItem> _items;
    private readonly TextBox _txtSearch = new() { Width = 260, PlaceholderText = "Search history" };
    private readonly FixedHeightComboBox _cmbStatus = new() { Width = 130 };
    private readonly DataGridView _dgv = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = true
    };
    private readonly TextBox _txtBody = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false
    };
    private readonly Label _lblDetails = new()
    {
        AutoSize = true,
        MaximumSize = new Size(1000, 0)
    };
    private readonly Button _btnResendSelected = new() { Text = "Resend Selected" };
    private readonly Button _btnOpenLog = new() { Text = "Open Log" };
    private readonly Button _btnDeleteSelected = new() { Text = "Delete Selected" };
    private readonly Button _btnDeleteAll = new() { Text = "Delete All History" };

    public SendHistoryForm(SmtpSettings smtpSettings, int intervalSeconds, SendRateOptions rateOptions, SendErrorMode errorMode, SendLogOptions logOptions)
    {
        _smtpSettings = smtpSettings;
        _intervalSeconds = intervalSeconds;
        _rateOptions = rateOptions;
        _errorMode = errorMode;
        _logOptions = logOptions;
        _items = _historyStore.LoadAll();

        Text = "Send History";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 720);

        BuildUi();
        LocalizationService.Apply(this);
        UiStyle.ApplyFormTheme(this);
        LoadRows(_items);
        ShowSelectedItem();
    }

    private void BuildUi()
    {
        _cmbStatus.Items.AddRange([
            LocalizationService.T("All"),
            LocalizationService.T("Success"),
            LocalizationService.T("Failed"),
            LocalizationService.T("Sending")
        ]);
        _cmbStatus.SelectedIndex = 0;
        UiStyle.ApplyComboBoxStyle(_cmbStatus);

        _dgv.Columns.Add("Timestamp", "Timestamp");
        _dgv.Columns.Add("RowNumber", "Row");
        _dgv.Columns.Add("ToAddress", "To");
        _dgv.Columns.Add("Campaign", "Campaign");
        _dgv.Columns.Add("Subject", "Subject");
        _dgv.Columns.Add("Status", "Status");
        _dgv.Columns.Add("Error", "Error");
        _dgv.Columns["Timestamp"]!.FillWeight = 95F;
        _dgv.Columns["RowNumber"]!.FillWeight = 45F;
        _dgv.Columns["ToAddress"]!.FillWeight = 130F;
        _dgv.Columns["Campaign"]!.FillWeight = 120F;
        _dgv.Columns["Subject"]!.FillWeight = 180F;
        _dgv.Columns["Status"]!.FillWeight = 70F;
        _dgv.Columns["Error"]!.FillWeight = 160F;
        _dgv.SelectionChanged += (_, _) => ShowSelectedItem();

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0)
        };
        filterPanel.Controls.Add(new Label { AutoSize = true, Text = "Search", Padding = new Padding(0, 8, 4, 0) });
        filterPanel.Controls.Add(_txtSearch);
        filterPanel.Controls.Add(new Label { AutoSize = true, Text = "Status", Padding = new Padding(12, 8, 4, 0) });
        filterPanel.Controls.Add(_cmbStatus);

        _txtSearch.TextChanged += (_, _) => ApplyFilter();
        _cmbStatus.SelectedIndexChanged += (_, _) => ApplyFilter();

        var previewLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8)
        };
        previewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        previewLayout.Controls.Add(_lblDetails, 0, 0);
        previewLayout.Controls.Add(_txtBody, 0, 1);

        var contentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
        contentLayout.Controls.Add(filterPanel, 0, 0);
        contentLayout.Controls.Add(_dgv, 0, 1);
        contentLayout.Controls.Add(previewLayout, 0, 2);

        var btnClose = new Button { Text = "Close" };
        UiStyle.ApplyButtonStyle(_btnResendSelected, _btnOpenLog, _btnDeleteSelected, _btnDeleteAll, btnClose);
        _btnResendSelected.Click += (_, _) => ResendSelected();
        _btnOpenLog.Click += (_, _) => OpenSelectedLog();
        _btnDeleteSelected.Click += (_, _) => DeleteSelectedHistory();
        _btnDeleteAll.Click += (_, _) => DeleteAllHistory();
        btnClose.Click += (_, _) => Close();

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 62,
            Padding = new Padding(4, 4, 4, 4),
            FlowDirection = FlowDirection.RightToLeft
        };
        buttonPanel.Controls.Add(btnClose);
        buttonPanel.Controls.Add(_btnDeleteAll);
        buttonPanel.Controls.Add(_btnDeleteSelected);
        buttonPanel.Controls.Add(_btnOpenLog);
        buttonPanel.Controls.Add(_btnResendSelected);

        Controls.Add(contentLayout);
        Controls.Add(buttonPanel);
    }

    private void LoadRows(IEnumerable<SendHistoryItem> items)
    {
        _dgv.Rows.Clear();
        foreach (var item in items)
        {
            var rowIndex = _dgv.Rows.Add(
                item.Timestamp == DateTime.MinValue ? string.Empty : item.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                item.RowNumber,
                item.ToAddress,
                GetCampaignSummary(item.CampaignInfo),
                item.Subject,
                LocalizationService.T(item.Status.ToString()),
                item.ErrorMessage);
            var row = _dgv.Rows[rowIndex];
            row.Tag = item;
            row.DefaultCellStyle.BackColor = item.Status switch
            {
                MailSendStatus.Success => UiStyle.SuccessSurface,
                MailSendStatus.Failed => UiStyle.ErrorSurface,
                _ => UiStyle.Surface
            };
        }
    }

    private void ApplyFilter()
    {
        var keyword = _txtSearch.Text.Trim();
        var status = LocalizationService.ToEnglish(Convert.ToString(_cmbStatus.SelectedItem) ?? "All");
        var filtered = _items.Where(item =>
            (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(item.Status.ToString(), status, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(keyword) ||
             item.ToAddress.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
             item.CampaignInfo.ProjectName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
             item.CampaignInfo.CampaignName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
             item.CampaignInfo.Memo.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
             item.Subject.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
             item.Body.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
             item.ErrorMessage.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)));

        LoadRows(filtered);
        ShowSelectedItem();
    }

    private void ShowSelectedItem()
    {
        var item = GetSelectedItems().FirstOrDefault();
        if (item is null)
        {
            _lblDetails.Text = LocalizationService.T("No history selected.");
            _txtBody.Text = string.Empty;
            _btnResendSelected.Enabled = false;
            _btnOpenLog.Enabled = false;
            _btnDeleteSelected.Enabled = false;
            _btnDeleteAll.Enabled = _items.Count > 0;
            return;
        }

        var ccText = item.CcAddresses.Count == 0 ? LocalizationService.T("None") : string.Join(", ", item.CcAddresses);
        var bccText = item.BccAddresses.Count == 0 ? LocalizationService.T("None") : string.Join(", ", item.BccAddresses);
        var attachmentsText = item.AttachmentPaths.Count == 0 ? LocalizationService.T("None") : string.Join(", ", item.AttachmentPaths.Select(Path.GetFileName));
        var campaignText = BuildCampaignDetailText(item.CampaignInfo);
        _lblDetails.Text = $"{LocalizationService.T("To")}: {item.ToAddress}    CC: {ccText}    BCC: {bccText}    {LocalizationService.T("Body Format")}: {item.BodyFormat}    {LocalizationService.T("Attachments")}: {attachmentsText}{campaignText}";
        _txtBody.Text = item.CanResend ? item.Body : LocalizationService.T("This log does not contain enough mail content to resend because privacy-safe logging is enabled.");
        _btnResendSelected.Enabled = GetSelectedItems().Any(selected => selected.CanResend);
        _btnOpenLog.Enabled = File.Exists(item.LogFilePath);
        _btnDeleteSelected.Enabled = GetSelectedItems().Count > 0;
        _btnDeleteAll.Enabled = _items.Count > 0;
    }

    private List<SendHistoryItem> GetSelectedItems()
    {
        return _dgv.SelectedRows
            .Cast<DataGridViewRow>()
            .Select(row => row.Tag as SendHistoryItem)
            .Where(item => item is not null)
            .Cast<SendHistoryItem>()
            .ToList();
    }

    private void ResendSelected()
    {
        var mails = GetSelectedItems()
            .Where(item => item.CanResend)
            .Select(item => new GeneratedMail
            {
                RowNumber = item.RowNumber,
                ToAddress = item.ToAddress,
                CcAddresses = item.CcAddresses,
                BccAddresses = item.BccAddresses,
                Subject = item.Subject,
                Body = item.Body,
                BodyFormat = item.BodyFormat,
                AttachmentPaths = item.AttachmentPaths,
                IsValid = true
            })
            .ToList();

        if (mails.Count == 0)
        {
            MessageBox.Show(LocalizationService.T("Selected history rows do not contain enough data to resend."), LocalizationService.T("Send History"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sendForm = new SendProgressForm(mails, _smtpSettings, BuildResendCampaignInfo(), _intervalSeconds, _rateOptions, _errorMode, _logOptions);
        sendForm.ShowDialog(this);
        ReloadHistory();
    }

    private void OpenSelectedLog()
    {
        var item = GetSelectedItems().FirstOrDefault();
        if (item is null || !File.Exists(item.LogFilePath))
        {
            return;
        }

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = item.LogFilePath,
            UseShellExecute = true
        });
    }

    private void DeleteSelectedHistory()
    {
        var selectedItems = GetSelectedItems();
        if (selectedItems.Count == 0)
        {
            return;
        }

        if (MessageBox.Show(
                string.Format(LocalizationService.T("Delete {0} selected history item(s)?"), selectedItems.Count),
                LocalizationService.T("Send History"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        var deletedCount = _historyStore.DeleteItems(selectedItems);
        if (deletedCount == 0)
        {
            MessageBox.Show(LocalizationService.T("Selected history items could not be deleted. Older CSV logs can only be removed with Delete All History."), LocalizationService.T("Send History"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ReloadHistory();
    }

    private void DeleteAllHistory()
    {
        if (_items.Count == 0)
        {
            return;
        }

        if (MessageBox.Show(
                LocalizationService.T("Delete all send history?"),
                LocalizationService.T("Send History"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }

        _historyStore.DeleteAll();
        ReloadHistory();
    }

    private void ReloadHistory()
    {
        _items = _historyStore.LoadAll();
        ApplyFilter();
    }

    private SendCampaignInfo BuildResendCampaignInfo()
    {
        var selectedItems = GetSelectedItems().Where(item => item.CanResend).ToList();
        if (selectedItems.Count == 0)
        {
            return new SendCampaignInfo();
        }

        var first = selectedItems[0].CampaignInfo;
        var allSame = selectedItems.All(item =>
            string.Equals(item.CampaignInfo.ProjectName, first.ProjectName, StringComparison.Ordinal) &&
            string.Equals(item.CampaignInfo.CampaignName, first.CampaignName, StringComparison.Ordinal) &&
            string.Equals(item.CampaignInfo.Memo, first.Memo, StringComparison.Ordinal));

        return allSame ? CloneCampaignInfo(first) : new SendCampaignInfo();
    }

    private static string GetCampaignSummary(SendCampaignInfo campaignInfo)
    {
        if (!string.IsNullOrWhiteSpace(campaignInfo.CampaignName))
        {
            return campaignInfo.CampaignName;
        }

        if (!string.IsNullOrWhiteSpace(campaignInfo.ProjectName))
        {
            return campaignInfo.ProjectName;
        }

        return string.Empty;
    }

    private static string BuildCampaignDetailText(SendCampaignInfo campaignInfo)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(campaignInfo.ProjectName))
        {
            parts.Add($"Project: {campaignInfo.ProjectName}");
        }

        if (!string.IsNullOrWhiteSpace(campaignInfo.CampaignName))
        {
            parts.Add($"Campaign: {campaignInfo.CampaignName}");
        }

        if (!string.IsNullOrWhiteSpace(campaignInfo.Memo))
        {
            parts.Add($"Memo: {campaignInfo.Memo}");
        }

        return parts.Count == 0 ? string.Empty : "    " + string.Join("    ", parts);
    }

    private static SendCampaignInfo CloneCampaignInfo(SendCampaignInfo campaignInfo)
    {
        return new SendCampaignInfo
        {
            ProjectName = campaignInfo.ProjectName,
            CampaignName = campaignInfo.CampaignName,
            Memo = campaignInfo.Memo
        };
    }
}
