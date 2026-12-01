using System.Diagnostics;
using CsvMailSender.Controls;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class UpdateForm : Form
{
    private readonly AppUpdateService _updateService;
    private readonly Func<AppSettings> _getSettings;
    private readonly Action _saveSettings;
    private readonly Func<bool> _hasUnsavedDraft;
    private readonly Action _saveDraftIfNeeded;
    private readonly Action<AppUpdateInfo?> _onUpdateInfoUpdated;
    private readonly Action<AppUpdateDownloadResult?> _onDownloadedUpdated;
    private readonly Action _requestRestartExit;

    private AppUpdateInfo? _updateInfo;
    private AppUpdateDownloadResult? _downloadedUpdate;
    private CancellationTokenSource? _downloadCts;
    private bool _isChecking;
    private bool _isDownloading;
    private bool _isBindingSettings;

    private readonly Label _lblStatusBadge = new() { AutoSize = true };
    private readonly Label _lblVersionSummary = new() { AutoSize = true };
    private readonly Label _lblAssetInfo = new() { AutoSize = true };
    private readonly TextBox _txtReleaseNotes = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill
    };
    private readonly ProgressBar _progressBar = new() { Dock = DockStyle.Top, Height = 20, Minimum = 0, Maximum = 100 };
    private readonly Label _lblProgress = new() { AutoSize = true };
    private readonly Button _btnCheckNow = new() { Text = "Check Now" };
    private readonly Button _btnDownload = new() { Text = "Download Update" };
    private readonly Button _btnCancelDownload = new() { Text = "Cancel Download", Enabled = false };
    private readonly Button _btnApplyAndRestart = new() { Text = "Update & Restart", Enabled = false };
    private readonly CheckBox _chkApplyOnExit = new() { Text = "Apply downloaded update when exiting", AutoSize = true };
    private readonly Button _btnSkipVersion = new() { Text = "Skip This Version" };
    private readonly Button _btnOpenReleasePage = new() { Text = "Open Release Page" };
    private readonly Button _btnOpenUpdatesFolder = new() { Text = "Open Updates Folder" };
    private readonly Button _btnClose = new() { Text = "Close" };

    private readonly CheckBox _chkCheckOnStartup = new() { Text = "Check for updates on startup", AutoSize = true };
    private readonly CheckBox _chkAutoDownload = new() { Text = "Automatically download updates in background", AutoSize = true };
    private readonly FixedHeightComboBox _cmbInterval = new() { Width = 180 };

    public UpdateForm(
        AppUpdateService updateService,
        AppUpdateInfo? initialInfo,
        AppUpdateDownloadResult? initialDownload,
        Func<AppSettings> getSettings,
        Action saveSettings,
        Func<bool> hasUnsavedDraft,
        Action saveDraftIfNeeded,
        Action<AppUpdateInfo?> onUpdateInfoUpdated,
        Action<AppUpdateDownloadResult?> onDownloadedUpdated,
        Action requestRestartExit)
    {
        _updateService = updateService;
        _updateInfo = initialInfo;
        _downloadedUpdate = initialDownload;
        _getSettings = getSettings;
        _saveSettings = saveSettings;
        _hasUnsavedDraft = hasUnsavedDraft;
        _saveDraftIfNeeded = saveDraftIfNeeded;
        _onUpdateInfoUpdated = onUpdateInfoUpdated;
        _onDownloadedUpdated = onDownloadedUpdated;
        _requestRestartExit = requestRestartExit;

        Text = "Software Update";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(760, 680);
        MinimumSize = new Size(640, 580);

        BuildUi();
        UiStyle.ApplyFormTheme(this);
        BindSettingsToUi();
        RefreshView();

        Shown += async (_, _) =>
        {
            if (_updateInfo is null)
            {
                await CheckNowAsync();
            }
        };
        FormClosing += (_, _) => _downloadCts?.Cancel();
    }

    private void BuildUi()
    {
        var summaryPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 3
        };
        summaryPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        summaryPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        summaryPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        summaryPanel.Controls.Add(_lblStatusBadge, 0, 0);
        summaryPanel.Controls.Add(_lblVersionSummary, 0, 1);
        summaryPanel.Controls.Add(_lblAssetInfo, 0, 2);

        var progressPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 3
        };
        progressPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        progressPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        progressPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        progressPanel.Controls.Add(_progressBar, 0, 0);
        progressPanel.Controls.Add(_lblProgress, 0, 1);
        progressPanel.Controls.Add(_chkApplyOnExit, 0, 2);

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 6, 0, 0)
        };
        UiStyle.ApplyButtonStyle(_btnCheckNow, _btnDownload, _btnCancelDownload, _btnApplyAndRestart, _btnSkipVersion, _btnOpenReleasePage, _btnOpenUpdatesFolder, _btnClose);
        UiStyle.ApplyPrimaryButtonStyle(_btnApplyAndRestart);
        actionPanel.Controls.Add(_btnCheckNow);
        actionPanel.Controls.Add(_btnDownload);
        actionPanel.Controls.Add(_btnCancelDownload);
        actionPanel.Controls.Add(_btnApplyAndRestart);
        actionPanel.Controls.Add(_btnSkipVersion);
        actionPanel.Controls.Add(_btnOpenReleasePage);
        actionPanel.Controls.Add(_btnOpenUpdatesFolder);

        var intervalPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 4, 0, 0)
        };
        intervalPanel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Check interval",
            Padding = new Padding(0, 8, 8, 0)
        });
        _cmbInterval.Items.AddRange([
            new IntervalChoice(0, LocalizationService.T("Startup only")),
            new IntervalChoice(1, LocalizationService.T("Every 1 hour")),
            new IntervalChoice(6, LocalizationService.T("Every 6 hours")),
            new IntervalChoice(12, LocalizationService.T("Every 12 hours")),
            new IntervalChoice(24, LocalizationService.T("Every 24 hours"))
        ]);
        _cmbInterval.DisplayMember = nameof(IntervalChoice.Label);
        UiStyle.ApplyComboBoxStyle(_cmbInterval);
        intervalPanel.Controls.Add(_cmbInterval);

        var settingsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        settingsPanel.Controls.Add(_chkCheckOnStartup);
        settingsPanel.Controls.Add(_chkAutoDownload);
        settingsPanel.Controls.Add(intervalPanel);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(UiStyle.CreateTitledCard("Update Status", summaryPanel), 0, 0);
        root.Controls.Add(UiStyle.CreateTitledCard("Release Notes", _txtReleaseNotes), 0, 1);
        root.Controls.Add(UiStyle.CreateTitledCard("Download & Apply", progressPanel), 0, 2);
        root.Controls.Add(actionPanel, 0, 3);
        root.Controls.Add(UiStyle.CreateTitledCard("Update Settings", settingsPanel), 0, 4);

        var closePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true
        };
        closePanel.Controls.Add(_btnClose);
        root.Controls.Add(closePanel, 0, 5);

        Controls.Add(root);

        _btnCheckNow.Click += async (_, _) => await CheckNowAsync();
        _btnDownload.Click += async (_, _) => await DownloadUpdateAsync();
        _btnCancelDownload.Click += (_, _) => _downloadCts?.Cancel();
        _btnApplyAndRestart.Click += (_, _) => ApplyUpdateAndRestart();
        _chkApplyOnExit.CheckedChanged += (_, _) => HandleApplyOnExitChanged();
        _btnSkipVersion.Click += (_, _) => ToggleSkipVersion();
        _btnOpenReleasePage.Click += (_, _) => OpenReleasePage();
        _btnOpenUpdatesFolder.Click += (_, _) => OpenUpdatesFolder();
        _btnClose.Click += (_, _) => Close();

        _chkCheckOnStartup.CheckedChanged += (_, _) => SaveQuickSettingsFromUi();
        _chkAutoDownload.CheckedChanged += (_, _) => SaveQuickSettingsFromUi();
        _cmbInterval.SelectedIndexChanged += (_, _) => SaveQuickSettingsFromUi();
    }

    private void BindSettingsToUi()
    {
        _isBindingSettings = true;
        try
        {
            var settings = _getSettings();
            _chkCheckOnStartup.Checked = settings.CheckUpdatesOnStartup;
            _chkAutoDownload.Checked = settings.AutoUpdateEnabled;
            _cmbInterval.Enabled = settings.CheckUpdatesOnStartup;

            var targetHours = settings.UpdateCheckIntervalHours;
            var match = _cmbInterval.Items.Cast<IntervalChoice>().FirstOrDefault(item => item.Hours == targetHours)
                        ?? _cmbInterval.Items.Cast<IntervalChoice>().FirstOrDefault(item => item.Hours == 6);
            if (match is not null)
            {
                _cmbInterval.SelectedItem = match;
            }
        }
        finally
        {
            _isBindingSettings = false;
        }
    }

    private void SaveQuickSettingsFromUi()
    {
        if (_isBindingSettings)
        {
            return;
        }

        var settings = _getSettings();
        settings.CheckUpdatesOnStartup = _chkCheckOnStartup.Checked;
        settings.AutoUpdateEnabled = _chkAutoDownload.Checked;
        if (_cmbInterval.SelectedItem is IntervalChoice choice)
        {
            settings.UpdateCheckIntervalHours = choice.Hours;
        }

        _cmbInterval.Enabled = settings.CheckUpdatesOnStartup;
        _saveSettings();
    }

    private async Task CheckNowAsync()
    {
        if (_isChecking)
        {
            return;
        }

        _isChecking = true;
        RefreshView();
        _lblProgress.Text = LocalizationService.T("Checking for updates...");

        try
        {
            var info = await _updateService.CheckForUpdatesAsync(CancellationToken.None);
            _updateInfo = info;

            var settings = _getSettings();
            settings.LastUpdateCheckUtcMs = info.CheckedAtUtc.ToUnixTimeMilliseconds();
            _saveSettings();

            _onUpdateInfoUpdated(info);
            _lblProgress.Text = info.HasUpdate
                ? string.Format(LocalizationService.T("Update v{0} is available."), info.LatestVersion)
                : string.Format(LocalizationService.T("You are using the latest version (v{0})."), info.CurrentVersion);
        }
        catch (Exception ex)
        {
            _lblProgress.Text = $"{LocalizationService.T("Update check failed:")} {ex.Message}";
        }
        finally
        {
            _isChecking = false;
            RefreshView();
        }
    }

    private async Task DownloadUpdateAsync()
    {
        if (_isDownloading || _updateInfo?.PrimaryAsset is null)
        {
            return;
        }

        _isDownloading = true;
        _progressBar.Value = 0;
        _downloadCts?.Dispose();
        _downloadCts = new CancellationTokenSource();
        RefreshView();

        var progress = new Progress<AppUpdateProgress>(p =>
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (p.Percent.HasValue)
            {
                _progressBar.Value = Math.Clamp(p.Percent.Value, 0, 100);
            }

            _lblProgress.Text = p.TotalBytes is > 0
                ? $"{p.Message} ({FormatBytes(p.DownloadedBytes)} / {FormatBytes(p.TotalBytes.Value)})"
                : p.Message;
        });

        try
        {
            var result = await _updateService.DownloadUpdateAsync(_updateInfo.PrimaryAsset, progress, _downloadCts.Token);
            _downloadedUpdate = result;
            _onDownloadedUpdated(result);
            _progressBar.Value = 100;
            _lblProgress.Text = result.Verified
                ? string.Format(LocalizationService.T("Downloaded and verified (SHA-256): {0}"), result.FileName)
                : string.Format(LocalizationService.T("Downloaded: {0}"), result.FileName);
        }
        catch (OperationCanceledException)
        {
            _lblProgress.Text = LocalizationService.T("Download cancelled.");
        }
        catch (Exception ex)
        {
            _lblProgress.Text = $"{LocalizationService.T("Download failed:")} {ex.Message}";
            MessageBox.Show(this, ex.Message, LocalizationService.T("Download Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _isDownloading = false;
            RefreshView();
        }
    }

    private void ApplyUpdateAndRestart()
    {
        if (_downloadedUpdate is null || !File.Exists(_downloadedUpdate.FilePath))
        {
            return;
        }

        if (_hasUnsavedDraft())
        {
            _saveDraftIfNeeded();
        }

        if (!AppUpdateService.CanSelfReplaceCurrentExecutable(out _, out var reason))
        {
            MessageBox.Show(
                this,
                $"{LocalizationService.T("In-place replacement is not available in this run mode.")}{Environment.NewLine}{reason}{Environment.NewLine}{Environment.NewLine}{LocalizationService.T("Opening the updates folder so you can launch the new binary manually.")}",
                LocalizationService.T("Software Update"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            OpenUpdatesFolder();
            return;
        }

        try
        {
            _updateService.ScheduleApplyOnExit(null);
            if (_updateService.LaunchDownloadedUpdateAndRestart(_downloadedUpdate.FilePath, relaunch: true))
            {
                DialogResult = DialogResult.OK;
                Close();
                _requestRestartExit();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationService.T("Update Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void HandleApplyOnExitChanged()
    {
        if (_downloadedUpdate is null || !File.Exists(_downloadedUpdate.FilePath))
        {
            _updateService.ScheduleApplyOnExit(null);
            return;
        }

        try
        {
            _updateService.ScheduleApplyOnExit(_chkApplyOnExit.Checked ? _downloadedUpdate.FilePath : null);
        }
        catch (Exception ex)
        {
            _chkApplyOnExit.Checked = false;
            MessageBox.Show(this, ex.Message, LocalizationService.T("Software Update"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ToggleSkipVersion()
    {
        if (_updateInfo is null)
        {
            return;
        }

        var settings = _getSettings();
        if (AppUpdateService.IsVersionSkipped(_updateInfo.LatestVersion, settings.SkippedUpdateVersion))
        {
            settings.SkippedUpdateVersion = string.Empty;
        }
        else
        {
            settings.SkippedUpdateVersion = _updateInfo.LatestVersion;
        }

        _saveSettings();
        _onUpdateInfoUpdated(_updateInfo);
        RefreshView();
    }

    private void OpenReleasePage()
    {
        var url = _updateInfo?.ReleaseUrl ?? AppUpdateService.GitHubReleasesPageUrl;
        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
    }

    private void OpenUpdatesFolder()
    {
        Directory.CreateDirectory(_updateService.UpdatesDirectory);
        Process.Start(new ProcessStartInfo { FileName = _updateService.UpdatesDirectory, UseShellExecute = true });
    }

    private void RefreshView()
    {
        var currentVersion = AppUpdateService.GetCurrentVersion();
        var settings = _getSettings();
        var hasDownloadedFile = _downloadedUpdate is not null && File.Exists(_downloadedUpdate.FilePath);

        if (_updateInfo is null)
        {
            _lblStatusBadge.Text = LocalizationService.T("Update status: Not checked yet");
            _lblStatusBadge.ForeColor = UiStyle.MutedText;
            _lblVersionSummary.Text = $"{LocalizationService.T("Current version")}: v{currentVersion}";
            _lblAssetInfo.Text = string.Empty;
            _txtReleaseNotes.Text = string.Empty;
        }
        else
        {
            var isSkipped = AppUpdateService.IsVersionSkipped(_updateInfo.LatestVersion, settings.SkippedUpdateVersion);
            if (_updateInfo.HasUpdate)
            {
                _lblStatusBadge.Text = isSkipped
                    ? string.Format(LocalizationService.T("Update available (v{0}) - Skipped"), _updateInfo.LatestVersion)
                    : string.Format(LocalizationService.T("New version available: v{0}"), _updateInfo.LatestVersion);
                _lblStatusBadge.ForeColor = isSkipped ? UiStyle.Warning : UiStyle.Accent;
            }
            else
            {
                _lblStatusBadge.Text = LocalizationService.T("Up to date");
                _lblStatusBadge.ForeColor = UiStyle.Success;
            }

            var checkedLocal = _updateInfo.CheckedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            _lblVersionSummary.Text = $"{LocalizationService.T("Current version")}: v{_updateInfo.CurrentVersion}    {LocalizationService.T("Latest version")}: v{_updateInfo.LatestVersion}    ({LocalizationService.T("Checked")}: {checkedLocal})";
            _lblAssetInfo.Text = _updateInfo.PrimaryAsset is not null
                ? $"{LocalizationService.T("Package")}: {_updateInfo.PrimaryAsset.Name} ({FormatBytes(_updateInfo.PrimaryAsset.Size)})"
                : LocalizationService.T("No Windows binary asset found for this release.");
            _txtReleaseNotes.Text = string.IsNullOrWhiteSpace(_updateInfo.Notes)
                ? LocalizationService.T("No release notes provided.")
                : _updateInfo.Notes.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);

            _btnSkipVersion.Text = LocalizationService.T(isSkipped ? "Unskip Version" : "Skip This Version");
        }

        _btnCheckNow.Enabled = !_isChecking && !_isDownloading;
        _btnDownload.Enabled = !_isChecking && !_isDownloading && _updateInfo?.HasUpdate == true && _updateInfo.PrimaryAsset is not null;
        _btnCancelDownload.Enabled = _isDownloading;
        _btnApplyAndRestart.Enabled = !_isDownloading && hasDownloadedFile;
        _chkApplyOnExit.Enabled = !_isDownloading && hasDownloadedFile;
        _chkApplyOnExit.Checked = hasDownloadedFile && string.Equals(_updateService.PendingUpdateOnExitPath, _downloadedUpdate?.FilePath, StringComparison.OrdinalIgnoreCase);
        _btnSkipVersion.Enabled = !_isChecking && _updateInfo?.HasUpdate == true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _downloadCts?.Cancel();
            _downloadCts?.Dispose();
        }

        base.Dispose(disposing);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.0} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }

    private sealed record IntervalChoice(int Hours, string Label)
    {
        public override string ToString() => Label;
    }
}
