using CsvMailSender.Controls;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class MailPreviewForm : Form
{
    private const string SendColumnName = "Send";
    private const string RowColumnName = "RowNumber";
    private const string ToColumnName = "ToAddress";
    private const string SubjectColumnName = "Subject";
    private const string StatusColumnName = "Status";
    private const int DefaultRowListHeight = 240;
    private const int MinimumRowListHeight = 140;
    private const int MinimumPreviewHeight = 300;
    private const int RowResizeBarHeight = 8;
    private const int DefaultTopPanelHeight = 200;
    private const int MinimumTopPanelHeight = 120;
    private const int MinimumMailPreviewPanelHeight = 360;

    private readonly SmtpSettings _smtpSettings;
    private readonly int _intervalSeconds;
    private readonly SendRateOptions _rateOptions;
    private readonly SmtpMailSender _smtpMailSender = new();
    private readonly MailPreviewFilterService _filterService = new();
    private readonly MailPreviewSelectionService _selectionService = new();
    private readonly MailPreviewHtmlRenderer _htmlRenderer = new();
    private readonly IReadOnlyList<GeneratedMail> _mails;
    private readonly Label _lblSummary = new()
    {
        AutoSize = true,
        Padding = new Padding(0, 0, 0, 6)
    };
    private readonly Label _lblStatus = new()
    {
        AutoSize = true,
        ForeColor = UiStyle.Error
    };
    private readonly DataGridView _dgv = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };
    private readonly FixedHeightComboBox _cmbFilterColumn = new() { Width = 180 };
    private readonly FixedHeightComboBox _cmbFilterMode = new() { Width = 140 };
    private readonly TextBox _txtFilterValue = new() { Width = 220, PlaceholderText = "Filter value" };
    private readonly Button _btnApplyFilter = new() { Text = "Apply Filter" };
    private readonly Button _btnClearFilter = new() { Text = "Clear Filter" };
    private readonly Button _btnCheckVisible = new() { Text = "Check Visible" };
    private readonly Button _btnUncheckVisible = new() { Text = "Uncheck Visible" };
    private readonly Label _lblRecipients = new()
    {
        AutoSize = true,
        MaximumSize = new Size(1000, 0)
    };
    private readonly Label _lblSubject = new() { AutoSize = true };
    private readonly Label _lblDetails = new()
    {
        AutoSize = true,
        MaximumSize = new Size(1000, 0)
    };
    private readonly TabControl _bodyPreviewTabs = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtBody = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill
    };
    private readonly WebBrowser _webBodyPreview = new()
    {
        Dock = DockStyle.Fill,
        ScriptErrorsSuppressed = true,
        AllowWebBrowserDrop = false,
        IsWebBrowserContextMenuEnabled = false,
        WebBrowserShortcutsEnabled = false
    };
    private readonly Button _btnStartSend = new() { Text = "Start Send" };
    private readonly Button _btnScheduleSend = new() { Text = "Schedule Send" };
    private readonly Button _btnTestSelectedRow = new() { Text = "Test Selected Row" };
    private readonly Button _btnCampaignInfo = new() { Text = "Campaign Info" };
    private readonly Label _lblCampaignInfo = new()
    {
        AutoSize = true,
        MaximumSize = new Size(420, 0),
        Margin = new Padding(12, 8, 4, 4)
    };
    private TableLayoutPanel? _rootLayout;
    private TableLayoutPanel? _mailContentLayout;
    private bool _isDraggingTopResizeBar;
    private bool _isDraggingRowResizeBar;
    private int _topResizeStartY;
    private int _topResizeStartHeight;
    private int _rowResizeStartY;
    private int _rowResizeStartHeight;
    private int _topPanelHeight = DefaultTopPanelHeight;
    private int _rowListHeight = DefaultRowListHeight;

    public IReadOnlyList<GeneratedMail> SelectedMails { get; private set; } = [];
    public SendCampaignInfo CampaignInfo { get; private set; } = new();
    public bool ScheduleRequested { get; private set; }
    public DateTime ScheduledStartAt { get; private set; }

    public MailPreviewForm(IReadOnlyList<GeneratedMail> mails, SmtpSettings smtpSettings, int intervalSeconds, SendRateOptions rateOptions)
    {
        _mails = mails;
        _smtpSettings = smtpSettings;
        _intervalSeconds = intervalSeconds;
        _rateOptions = rateOptions;

        Text = "Mail Preview";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 880);

        BuildGrid();
        BuildFilterChoices();
        ConfigureWebPreviewSafety();
        BuildUi();
        UiStyle.ApplyFormTheme(this);
        LoadRows();
        RefreshSummary();
        SelectFirstVisibleRow();
    }

    private void BuildGrid()
    {
        var sendColumn = new DataGridViewCheckBoxColumn
        {
            Name = SendColumnName,
            HeaderText = "Send",
            Width = 60,
            FillWeight = 35F
        };
        _dgv.Columns.Add(sendColumn);
        _dgv.Columns.Add(RowColumnName, "Row");
        _dgv.Columns.Add(ToColumnName, "To");
        _dgv.Columns.Add(SubjectColumnName, "Subject");
        _dgv.Columns.Add(StatusColumnName, "Status");

        var rowColumn = _dgv.Columns[RowColumnName]!;
        var toColumn = _dgv.Columns[ToColumnName]!;
        var subjectColumn = _dgv.Columns[SubjectColumnName]!;
        var statusColumn = _dgv.Columns[StatusColumnName]!;
        rowColumn.FillWeight = 45F;
        toColumn.FillWeight = 120F;
        subjectColumn.FillWeight = 170F;
        statusColumn.FillWeight = 180F;

        foreach (DataGridViewColumn column in _dgv.Columns)
        {
            column.ReadOnly = column.Name != SendColumnName;
        }

        _dgv.SelectionChanged += (_, _) => ShowSelectedMail();
        _dgv.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_dgv.IsCurrentCellDirty)
            {
                _dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };
        _dgv.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && _dgv.Columns[e.ColumnIndex].Name == SendColumnName)
            {
                RefreshSummary();
            }
        };
    }

    private void BuildFilterChoices()
    {
        _cmbFilterMode.Items.AddRange([
            LocalizationService.T("Contains"),
            LocalizationService.T("Equals"),
            LocalizationService.T("Starts With"),
            LocalizationService.T("Ends With"),
            LocalizationService.T("Is Empty"),
            LocalizationService.T("Is Not Empty")
        ]);
        _cmbFilterMode.SelectedIndex = 0;

        _cmbFilterColumn.DataSource = _filterService.BuildFields(_mails);
        UiStyle.ApplyComboBoxStyle(_cmbFilterColumn, _cmbFilterMode);
        UiStyle.ApplyButtonStyle(_btnApplyFilter, _btnClearFilter, _btnCheckVisible, _btnUncheckVisible, _btnStartSend, _btnScheduleSend, _btnTestSelectedRow, _btnCampaignInfo);
        ApplyFilterRowControlHeight();
    }

    private void ApplyFilterRowControlHeight()
    {
        foreach (var control in new Control[] { _cmbFilterColumn, _cmbFilterMode, _txtFilterValue })
        {
            control.Height = UiStyle.ControlHeight;
            control.MinimumSize = new Size(control.MinimumSize.Width, UiStyle.ControlHeight);
            control.Margin = new Padding(4);
        }
    }

    private void BuildUi()
    {
        var rowListPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0)
        };
        rowListPanel.Controls.Add(_dgv);

        var previewLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(0) };
        previewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        previewLayout.Controls.Add(_lblRecipients, 0, 0);
        previewLayout.Controls.Add(_lblSubject, 0, 1);
        previewLayout.Controls.Add(_lblDetails, 0, 2);
        previewLayout.Controls.Add(_lblStatus, 0, 3);
        previewLayout.Controls.Add(BuildBodyPreviewTabs(), 0, 4);

        var rowResizeBar = new Panel
        {
            Dock = DockStyle.Fill,
            Height = RowResizeBarHeight,
            Margin = new Padding(8, 1, 8, 3),
            BackColor = UiStyle.Splitter,
            Cursor = Cursors.HSplit
        };
        rowResizeBar.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _isDraggingRowResizeBar = true;
            _rowResizeStartY = Cursor.Position.Y;
            _rowResizeStartHeight = _rowListHeight;
            rowResizeBar.Capture = true;
        };
        rowResizeBar.MouseMove += (_, _) => UpdateRowListHeightFromDrag();
        rowResizeBar.MouseUp += (_, _) => EndRowListHeightDrag(rowResizeBar);

        var mailContentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0)
        };
        mailContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DefaultRowListHeight));
        mailContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, RowResizeBarHeight + 4));
        mailContentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mailContentLayout.Controls.Add(rowListPanel, 0, 0);
        mailContentLayout.Controls.Add(rowResizeBar, 0, 1);
        mailContentLayout.Controls.Add(previewLayout, 0, 2);
        mailContentLayout.Resize += (_, _) => SetRowListHeight(_rowListHeight);
        mailContentLayout.MouseMove += (_, _) => UpdateRowListHeightFromDrag();
        mailContentLayout.MouseUp += (_, _) => EndRowListHeightDrag(rowResizeBar);
        MouseMove += (_, _) => UpdateRowListHeightFromDrag();
        MouseUp += (_, _) => EndRowListHeightDrag(rowResizeBar);
        _mailContentLayout = mailContentLayout;

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            MinimumSize = new Size(0, 86),
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 8),
            Padding = new Padding(0, 0, 0, 8)
        };
        filterPanel.Controls.Add(new Label { AutoSize = true, Text = "Filter", Padding = new Padding(0, 8, 4, 0) });
        filterPanel.Controls.Add(_cmbFilterColumn);
        filterPanel.Controls.Add(_cmbFilterMode);
        filterPanel.Controls.Add(_txtFilterValue);
        filterPanel.Controls.Add(_btnApplyFilter);
        filterPanel.Controls.Add(_btnClearFilter);
        filterPanel.Controls.Add(_btnCheckVisible);
        filterPanel.Controls.Add(_btnUncheckVisible);
        filterPanel.Controls.Add(_lblCampaignInfo);

        var topLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 0, 0, 8),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topLayout.Controls.Add(_lblSummary, 0, 0);
        topLayout.Controls.Add(filterPanel, 0, 1);

        var topScrollPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(0)
        };
        topScrollPanel.Controls.Add(topLayout);
        topScrollPanel.Resize += (_, _) =>
        {
            topLayout.Width = Math.Max(0, topScrollPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        };

        var topResizeBar = new Panel
        {
            Dock = DockStyle.Fill,
            Height = RowResizeBarHeight,
            Margin = new Padding(8, 2, 8, 4),
            BackColor = UiStyle.Splitter,
            Cursor = Cursors.HSplit
        };
        topResizeBar.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _isDraggingTopResizeBar = true;
            _topResizeStartY = Cursor.Position.Y;
            _topResizeStartHeight = _topPanelHeight;
            topResizeBar.Capture = true;
        };
        topResizeBar.MouseMove += (_, _) => UpdateTopPanelHeightFromDrag();
        topResizeBar.MouseUp += (_, _) => EndTopPanelHeightDrag(topResizeBar);

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DefaultTopPanelHeight));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, RowResizeBarHeight + 6));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootLayout.Controls.Add(UiStyle.CreateTitledCard("Selection and Filters", topScrollPanel), 0, 0);
        rootLayout.Controls.Add(topResizeBar, 0, 1);
        rootLayout.Controls.Add(UiStyle.CreateTitledCard("Mail Preview", mailContentLayout), 0, 2);
        rootLayout.Resize += (_, _) => SetTopPanelHeight(_topPanelHeight);
        rootLayout.MouseMove += (_, _) => UpdateTopPanelHeightFromDrag();
        rootLayout.MouseUp += (_, _) => EndTopPanelHeightDrag(topResizeBar);
        _rootLayout = rootLayout;

        var buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 68, Padding = new Padding(8, 6, 12, 18) };
        var btnClose = new Button { Text = "Close" };
        UiStyle.ApplyButtonStyle(btnClose);

        btnClose.Click += (_, _) => Close();
        _btnApplyFilter.Click += (_, _) => ApplyFilter();
        _btnClearFilter.Click += (_, _) => ClearFilter();
        _btnCheckVisible.Click += (_, _) => SetVisibleRowsCheckedState(true);
        _btnUncheckVisible.Click += (_, _) => SetVisibleRowsCheckedState(false);
        _btnCampaignInfo.Click += (_, _) => EditCampaignInfo();
        _btnTestSelectedRow.Click += async (_, _) => await TestSelectedRowAsync();
        _btnStartSend.Click += (_, _) => StartSelectedSend();
        _btnScheduleSend.Click += (_, _) => ScheduleSelectedSend();

        buttonPanel.Controls.Add(btnClose);
        buttonPanel.Controls.Add(_btnTestSelectedRow);
        buttonPanel.Controls.Add(_btnCampaignInfo);
        buttonPanel.Controls.Add(_btnScheduleSend);
        buttonPanel.Controls.Add(_btnStartSend);

        Controls.Add(rootLayout);
        Controls.Add(buttonPanel);
        MouseMove += (_, _) => UpdateTopPanelHeightFromDrag();
        MouseUp += (_, _) => EndTopPanelHeightDrag(topResizeBar);

        var errorCount = _mails.Count(mail => !mail.IsValid);
        if (errorCount > 0)
        {
            var firstErrors = _mails
                .Where(mail => !mail.IsValid)
                .Take(5)
                .Select(mail => $"{LocalizationService.T("Row")} {mail.RowNumber}: {string.Join(" / ", mail.ValidationErrors.Select(LocalizationService.UserMessage))}");

            MessageBox.Show(
                $"{string.Format(LocalizationService.T("Please resolve {0} error(s), or uncheck those rows before sending."), errorCount)}{Environment.NewLine}{Environment.NewLine}{string.Join(Environment.NewLine, firstErrors)}",
                LocalizationService.T("Validation"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        RefreshCampaignInfoLabel();
    }

    private void LoadRows()
    {
        foreach (var mail in _mails)
        {
            var rowIndex = _dgv.Rows.Add(mail.IsValid, mail.RowNumber, mail.ToAddress, mail.Subject, mail.IsValid ? "OK" : string.Join(" / ", mail.ValidationErrors.Select(LocalizationService.UserMessage)));
            var row = _dgv.Rows[rowIndex];
            row.Tag = mail;
            if (!mail.IsValid)
            {
                row.DefaultCellStyle.BackColor = UiStyle.ErrorSurface;
            }
        }
    }

    private void ApplyFilter()
    {
        var field = _cmbFilterColumn.SelectedItem as MailPreviewFilterField;
        var mode = LocalizationService.ToEnglish(Convert.ToString(_cmbFilterMode.SelectedItem) ?? "Contains");
        var filterValue = _txtFilterValue.Text;

        foreach (DataGridViewRow row in _dgv.Rows)
        {
            var mail = row.Tag as GeneratedMail;
            row.Visible = mail is not null && _filterService.Matches(mail, field, mode, filterValue);
        }

        RefreshSummary();
        SelectFirstVisibleRow();
    }

    private void ClearFilter()
    {
        _txtFilterValue.Text = string.Empty;
        if (_cmbFilterMode.Items.Count > 0)
        {
            _cmbFilterMode.SelectedIndex = 0;
        }

        foreach (DataGridViewRow row in _dgv.Rows)
        {
            row.Visible = true;
        }

        RefreshSummary();
        SelectFirstVisibleRow();
    }

    private void SetVisibleRowsCheckedState(bool isChecked)
    {
        foreach (DataGridViewRow row in _dgv.Rows)
        {
            if (row.Visible)
            {
                row.Cells[SendColumnName].Value = isChecked;
            }
        }

        RefreshSummary();
    }

    private void StartSelectedSend()
    {
        var result = _selectionService.Validate(GetCheckedMails());
        if (result.State == MailSelectionState.Empty)
        {
            MessageBox.Show(LocalizationService.T(result.Message), LocalizationService.T("Start Send"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (result.State == MailSelectionState.Invalid)
        {
            MessageBox.Show(LocalizationService.T(result.Message), LocalizationService.T("Start Send"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!ConfirmFinalSend(result.Mails, isScheduled: false, scheduledStartAt: DateTime.MinValue))
        {
            return;
        }

        SelectedMails = result.Mails;
        ScheduleRequested = false;
        ScheduledStartAt = DateTime.MinValue;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ScheduleSelectedSend()
    {
        var selectedMails = GetCheckedValidMails(showMessages: true);
        if (selectedMails.Count == 0)
        {
            return;
        }

        using var form = new ScheduleSendForm();
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (!ConfirmFinalSend(selectedMails, isScheduled: true, scheduledStartAt: form.ScheduledAt))
        {
            return;
        }

        SelectedMails = selectedMails;
        ScheduleRequested = true;
        ScheduledStartAt = form.ScheduledAt;
        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task TestSelectedRowAsync()
    {
        var mail = GetCurrentMail();
        if (mail is null)
        {
            MessageBox.Show(LocalizationService.T("Please select a row first."), LocalizationService.T("Test Selected Row"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!mail.IsValid)
        {
            MessageBox.Show(LocalizationService.T("The selected row has validation errors. Resolve them before test sending."), LocalizationService.T("Test Selected Row"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var target = ResolveTestRecipient(_smtpSettings);

        try
        {
            UseWaitCursor = true;
            _btnTestSelectedRow.Enabled = false;
            await _smtpMailSender.SendPreviewTestMailAsync(_smtpSettings, mail, target, CancellationToken.None);
            MessageBox.Show(string.Format(LocalizationService.T("Test mail for row {0} sent to: {1}"), mail.RowNumber, target), LocalizationService.T("Test Selected Row"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.T("Test Selected Row Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
            _btnTestSelectedRow.Enabled = true;
        }
    }

    private void ShowSelectedMail()
    {
        var mail = GetCurrentMail();
        if (mail is null)
        {
            return;
        }

        var ccText = mail.CcAddresses.Count == 0 ? LocalizationService.T("None") : string.Join(", ", mail.CcAddresses);
        var bccText = mail.BccAddresses.Count == 0 ? LocalizationService.T("None") : string.Join(", ", mail.BccAddresses);
        _lblRecipients.Text = $"{LocalizationService.T("To")}: {mail.ToAddress}    CC: {ccText}    BCC: {bccText}";
        _lblSubject.Text = $"{LocalizationService.T("Subject")}: {mail.Subject}";
        var attachmentsText = mail.AttachmentPaths.Count == 0
            ? LocalizationService.T("None")
            : string.Join(", ", mail.AttachmentPaths.Select(Path.GetFileName));
        _lblDetails.Text = $"{LocalizationService.T("Body Format")}: {mail.BodyFormat}    {LocalizationService.T("Attachments")}: {attachmentsText}";
        _lblStatus.Text = mail.IsValid ? $"{LocalizationService.T("Status")}: OK" : $"{LocalizationService.T("Status")}: {string.Join(" / ", mail.ValidationErrors.Select(LocalizationService.UserMessage))}";
        _lblStatus.ForeColor = mail.IsValid ? UiStyle.Success : UiStyle.Error;
        _txtBody.Text = mail.Body;
        _webBodyPreview.DocumentText = _htmlRenderer.Render(mail);
    }

    private void EditCampaignInfo()
    {
        using var form = new CampaignInfoForm(CampaignInfo);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        CampaignInfo = form.ResultCampaignInfo;
        RefreshCampaignInfoLabel();
    }

    private void ConfigureWebPreviewSafety()
    {
        _webBodyPreview.NewWindow += (_, e) => e.Cancel = true;
        _webBodyPreview.Navigating += (_, e) =>
        {
            var url = e.Url?.ToString() ?? string.Empty;
            if (!url.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
            }
        };
    }

    private Control BuildBodyPreviewTabs()
    {
        if (_bodyPreviewTabs.TabPages.Count == 0)
        {
            var renderedTab = new TabPage(LocalizationService.T("Rendered"));
            var sourceTab = new TabPage(LocalizationService.T("Source"));
            renderedTab.Controls.Add(_webBodyPreview);
            sourceTab.Controls.Add(_txtBody);
            _bodyPreviewTabs.TabPages.Add(renderedTab);
            _bodyPreviewTabs.TabPages.Add(sourceTab);
        }

        return _bodyPreviewTabs;
    }

    private void RefreshSummary()
    {
        var totalCount = _mails.Count;
        var visibleRows = _dgv.Rows.Cast<DataGridViewRow>().Count(row => row.Visible);
        var checkedRows = _dgv.Rows.Cast<DataGridViewRow>().Count(IsRowChecked);
        var invalidCheckedRows = _dgv.Rows.Cast<DataGridViewRow>()
            .Where(IsRowChecked)
            .Select(row => row.Tag as GeneratedMail)
            .Count(mail => mail is not null && !mail.IsValid);

        var selectedValidMails = _dgv.Rows.Cast<DataGridViewRow>()
            .Where(IsRowChecked)
            .Select(row => row.Tag as GeneratedMail)
            .Where(mail => mail is not null && mail.IsValid)
            .Cast<GeneratedMail>()
            .ToList();
        var estimatedSeconds = SendDurationEstimator.EstimateTotalSeconds(selectedValidMails, _intervalSeconds, _rateOptions);
        var estimatedText = selectedValidMails.Count > 0
            ? $"{LocalizationService.T("Estimated send time")}: {SendDurationEstimator.FormatDuration(estimatedSeconds)} / {LocalizationService.T("Estimated completion")}: {FormatEstimatedCompletion(DateTime.Now, estimatedSeconds)}"
            : $"{LocalizationService.T("Estimated send time")}: -";

        _lblSummary.Text = $"{LocalizationService.T("Rows")}: {LocalizationService.T("Total")} {totalCount} / {LocalizationService.T("Visible")} {visibleRows} / {LocalizationService.T("Selected")} {checkedRows} / {LocalizationService.T("Invalid Selected")} {invalidCheckedRows}    {estimatedText}";
        _btnStartSend.Enabled = checkedRows > 0 && invalidCheckedRows == 0;
        _btnScheduleSend.Enabled = checkedRows > 0 && invalidCheckedRows == 0;
    }

    private static string FormatEstimatedCompletion(DateTime startAt, int estimatedSeconds)
    {
        return startAt.AddSeconds(Math.Max(0, estimatedSeconds)).ToString("yyyy-MM-dd HH:mm");
    }

    private void RefreshCampaignInfoLabel()
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(CampaignInfo.ProjectName))
        {
            parts.Add($"{LocalizationService.T("Project")}: {CampaignInfo.ProjectName}");
        }

        if (!string.IsNullOrWhiteSpace(CampaignInfo.CampaignName))
        {
            parts.Add($"{LocalizationService.T("Campaign")}: {CampaignInfo.CampaignName}");
        }

        if (!string.IsNullOrWhiteSpace(CampaignInfo.Memo))
        {
            parts.Add($"{LocalizationService.T("Memo")}: {CampaignInfo.Memo}");
        }

        _lblCampaignInfo.Text = parts.Count == 0
            ? LocalizationService.T("Campaign Info: none")
            : string.Join("    ", parts);
    }

    private void SelectFirstVisibleRow()
    {
        var firstVisibleRow = _dgv.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => row.Visible);
        if (firstVisibleRow is null)
        {
            return;
        }

        _dgv.ClearSelection();
        firstVisibleRow.Selected = true;
        _dgv.CurrentCell = firstVisibleRow.Cells[RowColumnName];
        ShowSelectedMail();
    }

    private GeneratedMail? GetCurrentMail()
    {
        return _dgv.CurrentRow?.Tag as GeneratedMail;
    }

    private static bool IsRowChecked(DataGridViewRow row)
    {
        return row.Visible && Convert.ToBoolean(row.Cells[SendColumnName].Value);
    }

    private List<GeneratedMail> GetCheckedMails()
    {
        return _dgv.Rows.Cast<DataGridViewRow>()
            .Where(IsRowChecked)
            .Select(row => row.Tag as GeneratedMail)
            .Where(mail => mail is not null)
            .Cast<GeneratedMail>()
            .ToList();
    }

    private List<GeneratedMail> GetCheckedValidMails(bool showMessages)
    {
        var result = _selectionService.Validate(GetCheckedMails());
        if (result.State == MailSelectionState.Valid)
        {
            return result.Mails.ToList();
        }

        if (showMessages)
        {
            var icon = result.State == MailSelectionState.Empty ? MessageBoxIcon.Information : MessageBoxIcon.Warning;
            MessageBox.Show(LocalizationService.T(result.Message), LocalizationService.T("Send"), MessageBoxButtons.OK, icon);
        }

        return [];
    }

    private bool ConfirmFinalSend(IReadOnlyList<GeneratedMail> mails, bool isScheduled, DateTime scheduledStartAt)
    {
        var summary = new SendFinalSummaryBuilder().Build(mails);
        var continueText = isScheduled ? LocalizationService.T("Schedule Send") : LocalizationService.T("Start Send");
        var titleText = isScheduled
            ? $"{LocalizationService.T("Review this summary before scheduling the send at")} {scheduledStartAt:yyyy-MM-dd HH:mm}."
            : LocalizationService.T("Review this summary before starting the send.");
        using var form = new SendFinalSummaryForm(summary, continueText, titleText);
        return form.ShowDialog(this) == DialogResult.OK;
    }

    private static string ResolveTestRecipient(SmtpSettings settings)
    {
        if (EmailValidator.IsValid(settings.TestToAddress))
        {
            return settings.TestToAddress;
        }

        if (EmailValidator.IsValid(settings.FromAddress))
        {
            return settings.FromAddress;
        }

        throw new InvalidOperationException(LocalizationService.T("Set Test To or From Address before sending a preview test email."));
    }

    private void SetRowListHeight(int requestedHeight)
    {
        if (_mailContentLayout is null || _mailContentLayout.RowStyles.Count == 0)
        {
            return;
        }

        var availableHeight = _mailContentLayout.ClientSize.Height - RowResizeBarHeight - 4;
        if (availableHeight <= 0)
        {
            return;
        }

        var maxHeight = Math.Max(MinimumRowListHeight, availableHeight - MinimumPreviewHeight);
        var safeHeight = Math.Max(MinimumRowListHeight, Math.Min(requestedHeight, maxHeight));
        _rowListHeight = safeHeight;
        _mailContentLayout.RowStyles[0].SizeType = SizeType.Absolute;
        _mailContentLayout.RowStyles[0].Height = safeHeight;
        _mailContentLayout.PerformLayout();
    }

    private void SetTopPanelHeight(int requestedHeight)
    {
        if (_rootLayout is null || _rootLayout.RowStyles.Count == 0)
        {
            return;
        }

        var availableHeight = _rootLayout.ClientSize.Height - RowResizeBarHeight - 6;
        if (availableHeight <= 0)
        {
            return;
        }

        var maxHeight = Math.Max(MinimumTopPanelHeight, availableHeight - MinimumMailPreviewPanelHeight);
        var safeHeight = Math.Max(MinimumTopPanelHeight, Math.Min(requestedHeight, maxHeight));
        _topPanelHeight = safeHeight;
        _rootLayout.RowStyles[0].SizeType = SizeType.Absolute;
        _rootLayout.RowStyles[0].Height = safeHeight;
        _rootLayout.PerformLayout();
    }

    private void UpdateRowListHeightFromDrag()
    {
        if (!_isDraggingRowResizeBar)
        {
            return;
        }

        SetRowListHeight(_rowResizeStartHeight + Cursor.Position.Y - _rowResizeStartY);
    }

    private void EndRowListHeightDrag(Control resizeBar)
    {
        if (!_isDraggingRowResizeBar)
        {
            return;
        }

        UpdateRowListHeightFromDrag();
        _isDraggingRowResizeBar = false;
        resizeBar.Capture = false;
    }

    private void UpdateTopPanelHeightFromDrag()
    {
        if (!_isDraggingTopResizeBar)
        {
            return;
        }

        SetTopPanelHeight(_topResizeStartHeight + Cursor.Position.Y - _topResizeStartY);
    }

    private void EndTopPanelHeightDrag(Control resizeBar)
    {
        if (!_isDraggingTopResizeBar)
        {
            return;
        }

        UpdateTopPanelHeightFromDrag();
        _isDraggingTopResizeBar = false;
        resizeBar.Capture = false;
    }
}
