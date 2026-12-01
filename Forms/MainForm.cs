using CsvMailSender.Controls;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;
using System.Diagnostics;

namespace CsvMailSender.Forms;

public sealed partial class MainForm : Form
{
    private const int DefaultBodyEditorHeight = 440;
    private const int MinimumBodyEditorHeight = 140;
    private const int BodyResizeBarHeight = 6;
    private const int LeftColumnInputWidth = 250;
    private const int CsvPathMinimumWidth = 220;
    private readonly SettingsStore _settingsStore;
    private readonly TemplateStore _templateStore;
    private readonly TemplateDraftService _templateDraftService = new();
    private readonly TemplateRenderer _templateRenderer = new();
    private readonly GeneratedMailBuilder _generatedMailBuilder;
    private readonly TagDetailsBuilder _tagDetailsBuilder;
    private readonly TemplateEditorAdapter _templateEditor;
    private readonly TemplateTagInsertionController _tagInsertion;
    private readonly TagDisplayController _tagDisplay;
    private readonly SendWorkflowController _sendWorkflow;
    private readonly CsvLoadProfileController _csvLoadProfiles;
    private readonly CsvWorkflowController _csvWorkflow;
    private readonly TemplateWorkflowController _templateWorkflow;
    private readonly SettingsTransferWorkflowController _settingsTransferWorkflow;
    private readonly SmtpWorkflowController _smtpWorkflow;
    private readonly AppUpdateController _appUpdateController;

    private readonly FixedHeightComboBox _cmbCsvLoadProfile = new() { Width = 220 };
    private readonly TextBox _txtCsvPath = new() { MinimumSize = new Size(CsvPathMinimumWidth, 0) };
    private readonly FixedHeightComboBox _cmbDelimiter = new() { Width = 130 };
    private readonly Label _lblDetectedDelimiter = new() { AutoSize = true };
    private readonly Label _lblRowCount = new() { AutoSize = true };
    private readonly Label _lblColumnCount = new() { AutoSize = true };
    private readonly FixedHeightComboBox _cmbEmailColumn = new() { Width = LeftColumnInputWidth };
    private readonly CheckBox _chkWatchCsvFolder = new() { Text = "Watch folder and auto reload" };
    private readonly CheckedListBox _clbCsvFiles = new()
    {
        Width = 220,
        Height = 120,
        HorizontalScrollbar = true
    };
    private readonly FixedHeightNumericUpDown _numSendIntervalSeconds = new() { Minimum = 1, Maximum = 3600, Value = 5 };
    private readonly FixedHeightNumericUpDown _numMaxPerMinute = new() { Minimum = 0, Maximum = 600, Value = 0 };
    private readonly FixedHeightNumericUpDown _numSameDomainWaitSeconds = new() { Minimum = 0, Maximum = 3600, Value = 0 };
    private readonly FixedHeightComboBox _cmbOnErrorMode = new() { Width = 180 };
    private readonly Button _btnCsvPreview = new() { Text = "CSV Preview" };
    private readonly Button _btnMailPreview = new() { Text = "Mail Preview" };
    private readonly Button _btnPreflightCheck = new() { Text = "Preflight Check" };
    private readonly Button _btnStartSend = new() { Text = "Start Send" };

    private readonly FixedHeightComboBox _cmbTemplate = new() { Width = 220 };
    private readonly TextBox _txtTemplateName = new() { Width = 420 };
    private readonly TextBox _txtTemplateSubject = new() { Width = 420 };
    private readonly FixedHeightComboBox _cmbTemplateBodyFormat = new() { Width = 140 };
    private readonly TextBox _txtTemplateCc = new() { Width = 420 };
    private readonly FixedHeightComboBox _cmbCcColumn = new() { Width = 220 };
    private readonly TextBox _txtTemplateBcc = new() { Width = 420 };
    private readonly FixedHeightComboBox _cmbBccColumn = new() { Width = 220 };
    private readonly TextBox _txtRequiredTags = new() { Width = 420, PlaceholderText = "Name, Company" };
    private readonly FixedHeightComboBox _cmbAttachmentColumn = new() { Width = 220 };
    private readonly ListBox _lstCommonAttachments = new() { Height = 92 };
    private readonly TextBox _txtTemplateBody = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        AcceptsReturn = true,
        AcceptsTab = true,
        WordWrap = false,
        MinimumSize = new Size(320, MinimumBodyEditorHeight)
    };
    private readonly FlowLayoutPanel _availableTagsPanel = new()
    {
        AutoSize = true,
        WrapContents = true,
        Margin = new Padding(4, 6, 4, 4)
    };
    private readonly TextBox _txtTagSearch = new() { Width = 260, PlaceholderText = "Search tags" };
    private readonly DataGridView _dgvTagDetails = new()
    {
        Height = 180,
        MinimumSize = new Size(640, 180),
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
        RowHeadersVisible = false,
        Dock = DockStyle.Fill,
        ScrollBars = ScrollBars.Both
    };
    private readonly ToolTip _tagToolTip = new();
    private readonly StatusStrip _startupStatusStrip = new() { SizingGrip = false, Visible = false };
    private readonly ToolStripStatusLabel _startupStatusLabel = new() { Text = "Starting CsvMail Sender..." };
    private readonly ToolStripProgressBar _startupProgressBar = new()
    {
        Minimum = 0,
        Maximum = 100,
        Value = 0,
        Width = 180
    };
    private readonly System.Windows.Forms.Timer _tagUpdateTimer = new() { Interval = 350 };

    private AppSettings _settings = new();
    private readonly Stopwatch _startupStopwatch = new();
    private bool _isInitialized;
    private bool _isThemeApplied;
    private bool _isTemplateDetailsVisible;
    private bool _isApplyingUiMode;
    private bool _deferUiModeAfterTagUpdate;
    private bool _isDraggingBodyResizeBar;
    private bool _hasTemplateDraftChanges;
    private int _bodyEditorHeight = DefaultBodyEditorHeight;
    private int _bodyResizeStartY;
    private int _bodyResizeStartHeight;
    private Control? _csvSettingsPanel;
    private TableLayoutPanel? _templateEditorLayout;
    private TableLayoutPanel? _templateDetailsPanel;
    private ResizableLeftPanelController? _leftPanelController;
    private ToolStripMenuItem? _toggleLeftPanelMenuItem;
    private ToolStripMenuItem? _basicUiModeMenuItem;
    private ToolStripMenuItem? _advancedUiModeMenuItem;
    private ToolStripMenuItem? _englishLanguageMenuItem;
    private ToolStripMenuItem? _japaneseLanguageMenuItem;
    private Button? _btnToggleTemplateDetails;
    private System.Windows.Forms.Timer? _startupHideTimer;
    private Panel? _updateBannerPanel;
    private Label? _lblUpdateBanner;
    private Button? _btnOpenUpdateDialog;
    private Button? _btnDismissUpdateBanner;
    private bool _updateBannerDismissed;

    public MainForm(SettingsStore settingsStore, TemplateStore templateStore)
    {
        _settingsStore = settingsStore;
        _templateStore = templateStore;
        _tagDetailsBuilder = new TagDetailsBuilder(_templateRenderer);
        _generatedMailBuilder = new GeneratedMailBuilder(_templateRenderer);
        _templateEditor = new TemplateEditorAdapter(
            _txtTemplateName,
            _txtTemplateSubject,
            _txtTemplateCc,
            _txtTemplateBcc,
            _txtRequiredTags,
            _txtTemplateBody,
            _cmbTemplateBodyFormat,
            _cmbCcColumn,
            _cmbBccColumn,
            _cmbAttachmentColumn,
            _lstCommonAttachments);
        _tagInsertion = new TemplateTagInsertionController(_txtTemplateSubject, _txtTemplateBody, GetCsvHeaders);
        _csvWorkflow = new CsvWorkflowController(
            this,
            _cmbDelimiter,
            _cmbEmailColumn,
            _chkWatchCsvFolder,
            _clbCsvFiles,
            _lblDetectedDelimiter,
            _lblRowCount,
            _lblColumnCount,
            () => _settings,
            _templateEditor.UpdateColumnChoices,
            UpdateAvailableTags,
            SelectMatchingCsvLoadProfile);
        _tagDisplay = new TagDisplayController(
            _availableTagsPanel,
            _txtTagSearch,
            _dgvTagDetails,
            _tagToolTip,
            _tagDetailsBuilder,
            _tagInsertion,
            () => _csvWorkflow.CurrentCsv,
            GetTagUsageSource);
        _sendWorkflow = new SendWorkflowController(
            this,
            EnsureCsvLoaded,
            BuildGeneratedMails,
            GetCurrentSmtpSettings,
            SaveSettings,
            () => _settings.SendIntervalSeconds,
            () => _settings.SendRate,
            () => _settings.SendErrorMode,
            () => _settings.SendLog);
        _templateWorkflow = new TemplateWorkflowController(
            this,
            _templateStore,
            _templateDraftService,
            _settingsStore,
            () => _settings,
            _cmbTemplate,
            _templateEditor,
            GetCsvHeaders,
            BuildTemplateFromEditor,
            () => _txtTemplateName.Text,
            ClearTemplateDraft,
            SaveSettings,
            MarkTemplateDraftDirty,
            () => _hasTemplateDraftChanges = false);
        _csvLoadProfiles = new CsvLoadProfileController(
            this,
            _settingsStore,
            () => _settings,
            _cmbCsvLoadProfile,
            _txtCsvPath,
            _cmbDelimiter,
            _cmbEmailColumn,
            _chkWatchCsvFolder,
            _numSendIntervalSeconds,
            _numMaxPerMinute,
            _numSameDomainWaitSeconds,
            () => _templateWorkflow.SelectedTemplate?.Name ?? _templateEditor.TemplateName,
            SaveTemplateDraftIfNeeded,
            _templateWorkflow.SelectTemplateByName,
            path => { _csvWorkflow.TryLoad(path); },
            _csvWorkflow.UpdateFolderWatcher);
        _settingsTransferWorkflow = new SettingsTransferWorkflowController(
            this,
            _settingsStore,
            _templateStore,
            () => _settings,
            settings => _settings = settings,
            SaveTemplateDraftIfNeeded,
            SaveSettings,
            ApplyImportedSettings);
        _smtpWorkflow = new SmtpWorkflowController(
            this,
            () => _settings,
            GetCurrentSmtpSettings,
            SaveSettings);
        _appUpdateController = new AppUpdateController(
            this,
            () => _settings,
            SaveSettings,
            () => _hasTemplateDraftChanges,
            SaveTemplateDraftIfNeeded,
            UpdateBannerFromUpdateState);
        _tagUpdateTimer.Tick += (_, _) =>
        {
            _tagUpdateTimer.Stop();
            UpdateAvailableTags();
        };

        _settings = _settingsStore.Load();
        LocalizationService.SetLanguage(_settings.Language);

        Text = "CsvMail Sender";
        Icon = AppIconProvider.LoadIcon();
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1440, 820);

        BackColor = UiStyle.AppBackground;
        ForeColor = UiStyle.Text;
        Font = UiStyle.AppFont;
        SuspendLayout();
        try
        {
            BuildUi();
        }
        finally
        {
            ResumeLayout(performLayout: false);
        }

        UpdateLanguageMenuChecks();
        FormClosing += (_, _) =>
        {
            _csvWorkflow.StopFolderWatcher();
            SaveTemplateDraftIfNeeded();
            _appUpdateController.ApplyPendingUpdateOnExitIfScheduled();
        };
    }

    private void SelectMatchingCsvLoadProfile()
    {
        _csvLoadProfiles.SelectMatching();
    }

    private void BuildUi()
    {
        var menuStrip = MainFormMenuBuilder.Build(new MainFormMenuParts(
            _settingsTransferWorkflow.ExportSettings,
            _settingsTransferWorkflow.ImportSettings,
            Close,
            ToggleLeftPanel,
            _smtpWorkflow.OpenSendHistory,
            _smtpWorkflow.OpenSmtpSettings,
            OpenSendLogSettings,
            () => _appUpdateController.OpenUpdateDialog(),
            ChangeUiMode,
            ChangeLanguage,
            item => _toggleLeftPanelMenuItem = item,
            item => _basicUiModeMenuItem = item,
            item => _advancedUiModeMenuItem = item,
            item => _englishLanguageMenuItem = item,
            item => _japaneseLanguageMenuItem = item));
        MainMenuStrip = menuStrip;
        Controls.Add(menuStrip);
        _startupStatusStrip.Items.Add(_startupStatusLabel);
        _startupStatusStrip.Items.Add(new ToolStripStatusLabel { Spring = true });
        _startupStatusStrip.Items.Add(_startupProgressBar);
        Controls.Add(_startupStatusStrip);

        _cmbDelimiter.DataSource = Enum.GetValues<CsvDelimiterMode>();
        BindSendErrorModeComboBox(_settings.SendErrorMode);
        _cmbTemplateBodyFormat.DataSource = Enum.GetValues<MailBodyFormat>();
        UiStyle.ApplyComboBoxStyle(_cmbCsvLoadProfile, _cmbDelimiter, _cmbEmailColumn, _cmbOnErrorMode, _cmbTemplate, _cmbTemplateBodyFormat, _cmbCcColumn, _cmbBccColumn, _cmbAttachmentColumn);
        UiStyle.ApplyNumericStyle(_numSendIntervalSeconds, _numMaxPerMinute, _numSameDomainWaitSeconds);

        var btnBrowseCsv = new Button { Text = "Browse" };
        var btnBrowseCsvFolder = new Button { Text = "Browse Folder" };
        var btnSaveCsvProfile = new Button { Text = "Save Profile" };
        var btnDeleteCsvProfile = new Button { Text = "Delete Profile" };
        var btnNewTemplate = new Button { Text = "New" };
        var btnSaveTemplate = new Button { Text = "Save Template" };
        var btnDuplicateTemplate = new Button { Text = "Duplicate" };
        var btnDeleteTemplate = new Button { Text = "Delete" };
        var btnTemplateHistory = new Button { Text = "History" };
        var btnAddAttachment = new Button { Text = "Add Files" };
        var btnRemoveAttachment = new Button { Text = "Remove" };
        var btnClearAttachments = new Button { Text = "Clear" };
        var btnToggleTemplateDetails = new Button { Text = "Show Details" };

        UiStyle.ApplyButtonStyle(
            btnBrowseCsv,
            btnBrowseCsvFolder,
            btnSaveCsvProfile,
            btnDeleteCsvProfile,
            btnNewTemplate,
            btnSaveTemplate,
            btnDuplicateTemplate,
            btnDeleteTemplate,
            btnTemplateHistory,
            btnAddAttachment,
            btnRemoveAttachment,
            btnClearAttachments,
            btnToggleTemplateDetails,
            _btnCsvPreview,
            _btnMailPreview,
            _btnPreflightCheck,
            _btnStartSend);

        _btnToggleTemplateDetails = btnToggleTemplateDetails;
        MainFormEventBinder.Bind(new MainFormEventBindingParts(
            btnSaveCsvProfile,
            btnDeleteCsvProfile,
            btnBrowseCsv,
            btnBrowseCsvFolder,
            btnNewTemplate,
            btnSaveTemplate,
            btnDuplicateTemplate,
            btnDeleteTemplate,
            btnTemplateHistory,
            btnAddAttachment,
            btnRemoveAttachment,
            btnClearAttachments,
            btnToggleTemplateDetails,
            _btnCsvPreview,
            _btnMailPreview,
            _btnPreflightCheck,
            _btnStartSend,
            _cmbCsvLoadProfile,
            _txtCsvPath,
            _cmbDelimiter,
            _cmbEmailColumn,
            _chkWatchCsvFolder,
            _clbCsvFiles,
            _numSendIntervalSeconds,
            _numMaxPerMinute,
            _numSameDomainWaitSeconds,
            _cmbOnErrorMode,
            _cmbTemplate,
            _txtTemplateName,
            _txtTemplateSubject,
            _txtTemplateCc,
            _cmbCcColumn,
            _txtTemplateBcc,
            _cmbBccColumn,
            _cmbTemplateBodyFormat,
            _txtRequiredTags,
            _cmbAttachmentColumn,
            _txtTemplateBody,
            _txtTagSearch,
            _csvLoadProfiles,
            _csvWorkflow,
            _templateWorkflow,
            _tagInsertion,
            _sendWorkflow,
            () => IsHandleCreated,
            action => BeginInvoke(action),
            BrowseCsv,
            BrowseCsvFolder,
            SaveSettings,
            SaveTemplateDraftIfNeeded,
            DuplicateTemplateFromEditor,
            AddCommonAttachments,
            RemoveSelectedCommonAttachment,
            ClearCommonAttachments,
            ToggleTemplateDetails,
            MarkTemplateDraftDirty,
            ScheduleAvailableTagsUpdate,
            EnsureCsvLoaded,
            OpenCsvPreview));

        var leftPanel = MainFormLayoutBuilder.BuildCsvSettingsPanel(new MainFormCsvSettingsLayoutParts(
            _cmbCsvLoadProfile,
            _txtCsvPath,
            _cmbDelimiter,
            _lblDetectedDelimiter,
            _lblRowCount,
            _lblColumnCount,
            _cmbEmailColumn,
            _chkWatchCsvFolder,
            _clbCsvFiles,
            _numSendIntervalSeconds,
            _numMaxPerMinute,
            _numSameDomainWaitSeconds,
            _cmbOnErrorMode,
            btnSaveCsvProfile,
            btnDeleteCsvProfile,
            btnBrowseCsv,
            btnBrowseCsvFolder,
            _btnCsvPreview,
            _btnMailPreview,
            _btnPreflightCheck,
            _btnStartSend));
        _csvSettingsPanel = leftPanel;
        var rightPanel = MainFormLayoutBuilder.BuildTemplateEditorPanel(new MainFormTemplateEditorLayoutParts(
            btnNewTemplate,
            btnSaveTemplate,
            btnDuplicateTemplate,
            btnDeleteTemplate,
            btnTemplateHistory,
            btnToggleTemplateDetails,
            btnAddAttachment,
            btnRemoveAttachment,
            btnClearAttachments,
            _cmbTemplate,
            _txtTemplateName,
            _txtTemplateSubject,
            _txtTemplateCc,
            _cmbCcColumn,
            _txtTemplateBcc,
            _cmbBccColumn,
            _cmbTemplateBodyFormat,
            _txtRequiredTags,
            _cmbAttachmentColumn,
            _lstCommonAttachments,
            _txtTemplateBody,
            _txtTagSearch,
            _availableTagsPanel,
            _dgvTagDetails,
            DefaultBodyEditorHeight,
            BodyResizeBarHeight,
            layout => _templateEditorLayout = layout,
            panel => _templateDetailsPanel = panel,
            BodyResizeMouseDown,
            BodyResizeMouseMove,
            BodyResizeMouseUp,
            BodyResizeCaptureChanged));

        var leftGroup = MainFormLayoutBuilder.CreateSectionCard("CSV and Send Settings", leftPanel);
        var rightGroup = MainFormLayoutBuilder.CreateSectionCard("Template Editor", rightPanel);

        var contentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ResizableLeftPanelController.DefaultLeftColumnWidth));
        contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ResizableLeftPanelController.SplitterBarWidth));
        contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        leftGroup.Margin = new Padding(0, 0, 6, 0);
        rightGroup.Margin = new Padding(6, 0, 0, 0);

        var splitterBar = new Panel
        {
            Dock = DockStyle.Fill,
            Width = ResizableLeftPanelController.SplitterBarWidth,
            Margin = new Padding(0),
            BackColor = UiStyle.Splitter,
            Cursor = Cursors.VSplit
        };

        contentLayout.Controls.Add(leftGroup, 0, 0);
        contentLayout.Controls.Add(splitterBar, 1, 0);
        contentLayout.Controls.Add(rightGroup, 2, 0);
        _leftPanelController = new ResizableLeftPanelController(contentLayout, leftGroup, rightGroup, splitterBar);
        _leftPanelController.CollapsedChanged += (_, _) => UpdateToggleLeftPanelMenuText();

        var hostPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 36, 12, 12)
        };
        var updateBanner = BuildUpdateBanner();
        hostPanel.Controls.Add(contentLayout);
        hostPanel.Controls.Add(updateBanner);
        Controls.Add(hostPanel);
        hostPanel.Resize += (_, _) => _leftPanelController.ApplyLayout();
        Shown += (_, _) =>
        {
            _startupStopwatch.Restart();
            LogStartupStep("shown");
            _leftPanelController.SetLeftColumnWidth(ResizableLeftPanelController.DefaultLeftColumnWidth);
            BeginInvoke(SafeInitializeState);
        };
    }

    private void BrowseCsv()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "CSV files|*.csv|Text files|*.txt|All files|*.*",
            FileName = _txtCsvPath.Text
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _chkWatchCsvFolder.Checked = false;
            _txtCsvPath.Text = dialog.FileName;
            if (_csvWorkflow.TryLoad(dialog.FileName))
            {
                SaveSettings();
            }
        }
    }

    private void BodyResizeMouseDown(Panel bodyResizeBar, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _isDraggingBodyResizeBar = true;
        _bodyResizeStartY = Cursor.Position.Y;
        _bodyResizeStartHeight = _bodyEditorHeight;
        bodyResizeBar.Capture = true;
    }

    private void BodyResizeMouseMove()
    {
        if (!_isDraggingBodyResizeBar)
        {
            return;
        }

        SetBodyEditorHeight(_bodyResizeStartHeight + Cursor.Position.Y - _bodyResizeStartY);
    }

    private void BodyResizeMouseUp(Panel bodyResizeBar)
    {
        _isDraggingBodyResizeBar = false;
        bodyResizeBar.Capture = false;
    }

    private void BodyResizeCaptureChanged()
    {
        _isDraggingBodyResizeBar = false;
    }

    private void BrowseCsvFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select a folder that contains CSV files",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(_txtCsvPath.Text) ? _txtCsvPath.Text : string.Empty
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _txtCsvPath.Text = dialog.SelectedPath;
            if (_csvWorkflow.TryLoad(dialog.SelectedPath))
            {
                _chkWatchCsvFolder.Checked = true;
                SaveSettings();
            }
        }
    }

    private void DuplicateTemplateFromEditor()
    {
        try
        {
            SaveTemplateDraftIfNeeded();
            var draft = _templateEditor.BuildDraft();
            var duplicatedName = string.IsNullOrWhiteSpace(draft.Name)
                ? "New Template - Copy"
                : $"{draft.Name.Trim()} - Copy";
            var duplicatedTemplate = new MailTemplate
            {
                Name = duplicatedName,
                Subject = draft.Subject,
                Body = draft.Body,
                BodyFormat = draft.BodyFormat,
                CcAddresses = draft.CcAddresses,
                BccAddresses = draft.BccAddresses,
                CcColumnName = draft.CcColumnName,
                BccColumnName = draft.BccColumnName,
                AttachmentColumnName = draft.AttachmentColumnName,
                CommonAttachmentPaths = draft.CommonAttachmentPaths.ToList(),
                RequiredTags = draft.RequiredTags.ToList()
            };

            _templateWorkflow.LoadDuplicatedTemplateIntoEditor(duplicatedTemplate);
            SaveTemplateDraftIfNeeded();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.T("Template Duplicate Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private MailTemplate BuildTemplateFromEditor()
    {
        return _templateEditor.BuildTemplate();
    }

    private void UpdateAvailableTags()
    {
        _tagUpdateTimer.Stop();
        _tagDisplay.UpdateAvailableTags(includeDetails: _settings.UiMode == UiMode.Advanced);
        if (!_deferUiModeAfterTagUpdate)
        {
            ApplyUiMode();
        }
    }

    private void ScheduleAvailableTagsUpdate()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        _tagUpdateTimer.Stop();
        _tagUpdateTimer.Start();
    }

    private TagUsageSource GetTagUsageSource()
    {
        return new TagUsageSource(
            _txtTemplateSubject.Text,
            _txtTemplateBody.Text,
            _txtTemplateCc.Text,
            _txtTemplateBcc.Text,
            _templateEditor.GetSelectedCcColumnName(),
            _templateEditor.GetSelectedBccColumnName(),
            _templateEditor.GetSelectedAttachmentColumnName());
    }

    private List<GeneratedMail> BuildGeneratedMails()
    {
        if (_csvWorkflow.CurrentCsv is null)
        {
            throw new InvalidOperationException("Please load a CSV file.");
        }

        var template = BuildTemplateFromEditor();
        var emailColumnName = Convert.ToString(_cmbEmailColumn.SelectedItem) ?? string.Empty;
        return _generatedMailBuilder.Build(_csvWorkflow.CurrentCsv, template, emailColumnName);
    }

    private bool EnsureCsvLoaded()
    {
        if (_csvWorkflow.CurrentCsv is not null)
        {
            return true;
        }

        MessageBox.Show(LocalizationService.T("Please load a CSV file."));
        return false;
    }

    private void OpenCsvPreview()
    {
        using var form = new CsvPreviewForm(_csvWorkflow.CurrentCsv!);
        form.ShowDialog(this);
    }

    private void MarkTemplateDraftDirty()
    {
        if (_templateWorkflow.IsLoadingTemplate)
        {
            return;
        }

        _hasTemplateDraftChanges = true;
    }

    private void SaveTemplateDraftIfNeeded()
    {
        if (!_hasTemplateDraftChanges)
        {
            return;
        }

        SaveTemplateDraft();
    }

    private void SaveTemplateDraft()
    {
        if (_templateWorkflow.IsLoadingTemplate)
        {
            return;
        }

        _templateDraftService.SaveDraft(
            _settings,
            _templateWorkflow.ActiveDraftSlotKey,
            _templateEditor.BuildDraft(),
            _txtTemplateName.Text,
            _txtTemplateSubject.Text,
            _txtTemplateBody.Text);
        _hasTemplateDraftChanges = false;
        _settingsStore.Save(_settings);
    }

    private void ClearTemplateDraft(string draftSlotKey)
    {
        _templateDraftService.ClearDraft(_settings, draftSlotKey);
        _hasTemplateDraftChanges = false;
        _settingsStore.Save(_settings);
    }

    private void SaveSettings()
    {
        _settings.LastCsvPath = _txtCsvPath.Text.Trim();
        _settings.Language = LocalizationService.LanguageCode;
        _settings.DelimiterMode = (CsvDelimiterMode)(_cmbDelimiter.SelectedItem ?? CsvDelimiterMode.Auto);
        _settings.EmailColumnName = Convert.ToString(_cmbEmailColumn.SelectedItem) ?? _settings.EmailColumnName;
        _settings.SendIntervalSeconds = (int)_numSendIntervalSeconds.Value;
        _settings.SendRate ??= new SendRateOptions();
        _settings.SendRate.MaxPerMinute = (int)_numMaxPerMinute.Value;
        _settings.SendRate.SameDomainWaitSeconds = (int)_numSameDomainWaitSeconds.Value;
        _settings.SendErrorMode = GetSelectedSendErrorMode();
        _settings.LastTemplateName = _templateEditor.TemplateName;
        _settingsStore.Save(_settings);
    }

    private void ApplySettingsToUi()
    {
        LocalizationService.SetLanguage(_settings.Language);
        if (_settings.SendErrorMode == SendErrorMode.Ask)
        {
            _settings.SendErrorMode = SendErrorMode.Stop;
        }

        ApplyLocalization();
        ApplyUiMode();
        _cmbDelimiter.SelectedItem = _settings.DelimiterMode;
        BindSendErrorModeComboBox(_settings.SendErrorMode);
        _numSendIntervalSeconds.Value = Math.Max(_numSendIntervalSeconds.Minimum, Convert.ToDecimal(_settings.SendIntervalSeconds));
        _numMaxPerMinute.Value = Math.Max(_numMaxPerMinute.Minimum, Math.Min(_numMaxPerMinute.Maximum, Convert.ToDecimal(_settings.SendRate?.MaxPerMinute ?? 0)));
        _numSameDomainWaitSeconds.Value = Math.Max(_numSameDomainWaitSeconds.Minimum, Math.Min(_numSameDomainWaitSeconds.Maximum, Convert.ToDecimal(_settings.SendRate?.SameDomainWaitSeconds ?? 0)));
        _txtCsvPath.Text = _settings.LastCsvPath;
    }

    private void ApplyImportedSettings()
    {
        _csvWorkflow.Reset();

        ApplySettingsToUi();
        _csvLoadProfiles.Refresh();
        _templateWorkflow.RefreshTemplates();
        _templateWorkflow.RestoreDraftIfAvailable();
        UpdateAvailableTags();
    }

    private SmtpSettings GetCurrentSmtpSettings()
    {
        return SmtpProfileSettingsService.GetCurrent(_settings);
    }

    private IReadOnlyList<string> GetCsvHeaders()
    {
        return _csvWorkflow.GetCsvHeaders();
    }

    private void AddCommonAttachments()
    {
        if (_templateEditor.AddCommonAttachments(this))
        {
            MarkTemplateDraftDirty();
        }
    }

    private void RemoveSelectedCommonAttachment()
    {
        if (_templateEditor.RemoveSelectedCommonAttachment())
        {
            MarkTemplateDraftDirty();
        }
    }

    private void ClearCommonAttachments()
    {
        if (_templateEditor.ClearCommonAttachments())
        {
            MarkTemplateDraftDirty();
        }
    }

    private void ToggleLeftPanel()
    {
        _leftPanelController?.Toggle();
    }

    private void UpdateToggleLeftPanelMenuText()
    {
        if (_toggleLeftPanelMenuItem is not null)
        {
            _toggleLeftPanelMenuItem.Text = LocalizationService.T(_leftPanelController?.IsCollapsed == true ? "Show Left Panel" : "Hide Left Panel");
        }
    }

    private void ChangeLanguage(AppLanguage language)
    {
        LocalizationService.SetLanguage(language == AppLanguage.Japanese ? "ja" : "en");
        _settings.Language = LocalizationService.LanguageCode;
        _settingsStore.Save(_settings);
        ApplyLocalization();
    }

    private void ChangeUiMode(UiMode uiMode)
    {
        _settings.UiMode = uiMode;
        _settingsStore.Save(_settings);
        ApplyUiMode();
    }

    private void ApplyLocalization()
    {
        LocalizationService.Apply(this);
        BindSendErrorModeComboBox(_settings.SendErrorMode);
        UpdateLanguageMenuChecks();
        UpdateUiModeMenuChecks();
        UpdateToggleLeftPanelMenuText();
        ApplyTemplateDetailsVisibility();
        UpdateBannerFromUpdateState(_appUpdateController.LatestInfo, _appUpdateController.DownloadedUpdate);
    }

    private void OpenSendLogSettings()
    {
        using var form = new SendLogSettingsForm(_settings.SendLog);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _settings.SendLog = form.ResultOptions;
        SaveSettings();
    }

    private void BindSendErrorModeComboBox(SendErrorMode selectedMode)
    {
        var safeSelectedMode = selectedMode == SendErrorMode.Ask ? SendErrorMode.Stop : selectedMode;
        _cmbOnErrorMode.DataSource = Enum.GetValues<SendErrorMode>()
            .Where(mode => mode != SendErrorMode.Ask)
            .Select(mode => new SendErrorModeComboBoxItem(mode))
            .ToList();
        _cmbOnErrorMode.DisplayMember = nameof(SendErrorModeComboBoxItem.DisplayText);
        _cmbOnErrorMode.ValueMember = nameof(SendErrorModeComboBoxItem.Value);
        _cmbOnErrorMode.SelectedValue = safeSelectedMode;
    }

    private SendErrorMode GetSelectedSendErrorMode()
    {
        return _cmbOnErrorMode.SelectedValue is SendErrorMode selectedMode
            ? selectedMode
            : _cmbOnErrorMode.SelectedItem is SendErrorModeComboBoxItem item
                ? item.Value
                : SendErrorMode.Stop;
    }

    private void UpdateLanguageMenuChecks()
    {
        if (_englishLanguageMenuItem is not null)
        {
            _englishLanguageMenuItem.Checked = LocalizationService.CurrentLanguage == AppLanguage.English;
        }

        if (_japaneseLanguageMenuItem is not null)
        {
            _japaneseLanguageMenuItem.Checked = LocalizationService.CurrentLanguage == AppLanguage.Japanese;
        }
    }

    private void ToggleTemplateDetails()
    {
        if (_settings.UiMode != UiMode.Advanced)
        {
            return;
        }

        _isTemplateDetailsVisible = !_isTemplateDetailsVisible;
        ApplyTemplateDetailsVisibility();
        UpdateBannerFromUpdateState(_appUpdateController.LatestInfo, _appUpdateController.DownloadedUpdate);
    }

    private void ApplyTemplateDetailsVisibility()
    {
        if (_templateEditorLayout is null || _templateDetailsPanel is null)
        {
            return;
        }

        var isAdvanced = _settings.UiMode == UiMode.Advanced;
        var showAdvancedDetails = isAdvanced && _isTemplateDetailsVisible;
        SetVisibleIfChanged(_templateDetailsPanel, true);
        UiModeVisibility.ApplyTemplateDetails(_templateDetailsPanel, showAdvancedDetails);
        _templateEditorLayout.RowStyles[2].SizeType = SizeType.AutoSize;
        _templateEditorLayout.RowStyles[2].Height = 0F;

        if (_btnToggleTemplateDetails is not null)
        {
            SetVisibleIfChanged(_btnToggleTemplateDetails, isAdvanced);
            _btnToggleTemplateDetails.Text = LocalizationService.T(_isTemplateDetailsVisible ? "Hide Details" : "Show Details");
        }
    }

    private void ApplyUiMode()
    {
        if (_isApplyingUiMode)
        {
            return;
        }

        _isApplyingUiMode = true;
        try
        {
            if (_csvSettingsPanel is not null)
            {
                UiModeVisibility.Apply(_csvSettingsPanel, _settings.UiMode);
                _csvWorkflow.UpdateFolderSourceControlsVisibility();
            }

            if (_templateEditorLayout is not null)
            {
                UiModeVisibility.Apply(_templateEditorLayout, _settings.UiMode);
            }

            ApplyTemplateDetailsVisibility();
        UpdateBannerFromUpdateState(_appUpdateController.LatestInfo, _appUpdateController.DownloadedUpdate);

            if (_dgvTagDetails is not null)
            {
                SetVisibleIfChanged(_dgvTagDetails, _settings.UiMode == UiMode.Advanced && _dgvTagDetails.Rows.Count > 0);
            }

            UpdateUiModeMenuChecks();
        }
        finally
        {
            _isApplyingUiMode = false;
        }
    }

    private void UpdateUiModeMenuChecks()
    {
        if (_basicUiModeMenuItem is not null)
        {
            _basicUiModeMenuItem.Checked = _settings.UiMode == UiMode.Basic;
        }

        if (_advancedUiModeMenuItem is not null)
        {
            _advancedUiModeMenuItem.Checked = _settings.UiMode == UiMode.Advanced;
        }
    }

    private void SetBodyEditorHeight(int requestedHeight)
    {
        if (_templateEditorLayout is null || _templateEditorLayout.RowStyles.Count <= 4)
        {
            return;
        }

        _bodyEditorHeight = Math.Max(MinimumBodyEditorHeight, requestedHeight);
        _templateEditorLayout.RowStyles[4].SizeType = SizeType.Absolute;
        _templateEditorLayout.RowStyles[4].Height = _bodyEditorHeight;
    }

    private static void SetVisibleIfChanged(Control control, bool visible)
    {
        if (control.Visible != visible)
        {
            control.Visible = visible;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _csvWorkflow.StopFolderWatcher();
            _tagUpdateTimer.Stop();
            _tagUpdateTimer.Dispose();
            _startupHideTimer?.Stop();
            _startupHideTimer?.Dispose();
            _startupHideTimer = null;
            _tagDisplay.UpdateAvailableTags(includeDetails: false);
            _tagToolTip.Dispose();
            _tagInsertion.Dispose();
            _appUpdateController.Dispose();
        }

        base.Dispose(disposing);
    }

    private Panel BuildUpdateBanner()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = UiStyle.SurfaceMuted,
            Padding = new Padding(10, 4, 10, 4),
            Visible = false
        };

        var label = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Left,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 6, 12, 0),
            ForeColor = UiStyle.Accent
        };

        var btnOpen = new Button { Text = "Check & Update" };
        var btnDismiss = new Button { Text = "Dismiss" };
        UiStyle.ApplyButtonStyle(btnOpen, btnDismiss);
        UiStyle.ApplyPrimaryButtonStyle(btnOpen);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };
        buttons.Controls.Add(btnOpen);
        buttons.Controls.Add(btnDismiss);

        btnOpen.Click += (_, _) => _appUpdateController.OpenUpdateDialog();
        btnDismiss.Click += (_, _) =>
        {
            _updateBannerDismissed = true;
            if (_updateBannerPanel is not null)
            {
                _updateBannerPanel.Visible = false;
            }
        };

        panel.Controls.Add(label);
        panel.Controls.Add(buttons);

        _updateBannerPanel = panel;
        _lblUpdateBanner = label;
        _btnOpenUpdateDialog = btnOpen;
        _btnDismissUpdateBanner = btnDismiss;
        return panel;
    }

    private void UpdateBannerFromUpdateState(AppUpdateInfo? info, AppUpdateDownloadResult? downloaded)
    {
        if (_updateBannerPanel is null || _lblUpdateBanner is null || IsDisposed)
        {
            return;
        }

        var show = info is not null &&
                   info.HasUpdate &&
                   !_updateBannerDismissed &&
                   !AppUpdateService.IsVersionSkipped(info.LatestVersion, _settings.SkippedUpdateVersion);

        if (!show || info is null)
        {
            _updateBannerPanel.Visible = false;
            return;
        }

        var hasDownloaded = downloaded is not null && File.Exists(downloaded.FilePath);
        _lblUpdateBanner.Text = hasDownloaded
            ? string.Format(LocalizationService.T("Update v{0} is downloaded and ready to install."), info.LatestVersion)
            : string.Format(LocalizationService.T("A new version (v{0}) is available."), info.LatestVersion);
        if (_btnOpenUpdateDialog is not null)
        {
            _btnOpenUpdateDialog.Text = LocalizationService.T(hasDownloaded ? "Update & Restart" : "Check & Update");
        }
        if (_btnDismissUpdateBanner is not null)
        {
            _btnDismissUpdateBanner.Text = LocalizationService.T("Dismiss");
        }

        _updateBannerPanel.Visible = true;
    }

}

internal sealed class SendErrorModeComboBoxItem
{
    public SendErrorModeComboBoxItem(SendErrorMode value)
    {
        Value = value;
        DisplayText = LocalizationService.SendErrorModeText(value);
    }

    public SendErrorMode Value { get; }

    public string DisplayText { get; }
}
