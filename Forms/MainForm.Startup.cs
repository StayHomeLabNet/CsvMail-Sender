using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed partial class MainForm
{
    private void SafeInitializeState()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;

        try
        {
            LogStartupStep("initialize-state-start");
            SetStartupProgress("Loading settings...", 8);
            InitializeState();
            LogStartupStep("initialize-state-end");
            BeginInvoke(ApplyStartupThemeAndContinue);
        }
        catch (Exception ex)
        {
            ShowStartupError(ex, "Startup Error");
        }
    }

    private void InitializeState()
    {
        SetStartupProgress("Loading settings...", 15);
        _settings = _settingsStore.Load();
        LogStartupStep("settings-loaded");
        LocalizationService.SetLanguage(_settings.Language);
        _settings.CsvLoadProfiles ??= [];
        SmtpProfileSettingsService.EnsureInitialized(_settings);
        LogStartupStep("smtp-profile-ready");

        SetStartupProgress("Preparing UI...", 30);
        ApplySettingsToUi();
        LogStartupStep("settings-applied-to-ui");

        SetStartupProgress("Restoring templates...", 45);
        _templateWorkflow.RefreshTemplates();
        LogStartupStep("templates-refreshed");
        _csvLoadProfiles.Refresh();
        _csvLoadProfiles.ApplySelected();
        LogStartupStep("csv-profiles-refreshed");
        _templateWorkflow.RestoreDraftIfAvailable();
        LogStartupStep("draft-restored");

        SetStartupProgress("Preparing UI...", 60);
        _deferUiModeAfterTagUpdate = true;
        UpdateAvailableTags();
        _deferUiModeAfterTagUpdate = false;
        LogStartupStep("tags-updated");
        ApplyUiMode();
        LogStartupStep("ui-mode-applied");
    }

    private void ApplyStartupThemeAndContinue()
    {
        try
        {
            SetStartupProgress("Applying theme...", 72);
            ApplyDeferredTheme();
            LogStartupStep("theme-applied");
            BeginInvoke(RestoreLastCsvAndFinishStartup);
        }
        catch (Exception ex)
        {
            ShowStartupError(ex, "Startup Error");
        }
    }

    private void RestoreLastCsvAndFinishStartup()
    {
        try
        {
            SetStartupProgress("Restoring CSV...", 86);
            RestoreLastCsvIfAvailable();
            LogStartupStep("csv-restored");
            SetStartupProgress("Ready", 100);
            LogStartupStep("startup-ready");
            ScheduleStartupProgressHide();
            _appUpdateController.StartBackgroundChecks();
        }
        catch (Exception ex)
        {
            ShowStartupError(ex, "CSV Restore Error");
        }
    }

    private void ApplyDeferredTheme()
    {
        if (_isThemeApplied)
        {
            return;
        }

        _isThemeApplied = true;
        SuspendLayout();
        try
        {
            UiStyle.ApplyFormTheme(this, applyLocalization: false);
        }
        finally
        {
            ResumeLayout(performLayout: true);
        }
    }

    private void RestoreLastCsvIfAvailable()
    {
        if (_csvWorkflow.LoadedCsv is not null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(_settings.LastCsvPath) &&
            (File.Exists(_settings.LastCsvPath) || Directory.Exists(_settings.LastCsvPath)))
        {
            _csvWorkflow.TryLoad(_settings.LastCsvPath);
        }
    }

    private void SetStartupProgress(string message, int value)
    {
        _startupHideTimer?.Stop();
        _startupStatusStrip.Visible = true;
        _startupStatusLabel.Text = LocalizationService.T(message);
        _startupProgressBar.Value = Math.Max(_startupProgressBar.Minimum, Math.Min(_startupProgressBar.Maximum, value));
    }

    private void ScheduleStartupProgressHide()
    {
        _startupHideTimer?.Stop();
        _startupHideTimer?.Dispose();
        _startupHideTimer = new System.Windows.Forms.Timer { Interval = 900 };
        _startupHideTimer.Tick += (_, _) =>
        {
            _startupHideTimer?.Stop();
            _startupStatusStrip.Visible = false;
        };
        _startupHideTimer.Start();
    }

    private void ShowStartupError(Exception ex, string caption)
    {
        LogStartupError(ex);
        SetStartupProgress("Startup failed", 100);
        MessageBox.Show(this, ex.Message, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static void LogStartupError(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.AppDataDirectory);
            var logPath = Path.Combine(AppPaths.AppDataDirectory, "startup-error.log");
            File.AppendAllText(
                logPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\r\n{ex}\r\n\r\n",
                System.Text.Encoding.UTF8);
        }
        catch
        {
            // Startup diagnostics should never become another startup failure.
        }
    }

    private void LogStartupStep(string step)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.AppDataDirectory);
            var logPath = Path.Combine(AppPaths.AppDataDirectory, "startup-timing.log");
            File.AppendAllText(
                logPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}\t{_startupStopwatch.ElapsedMilliseconds,6} ms\t{step}\r\n",
                System.Text.Encoding.UTF8);
        }
        catch
        {
            // Startup timing is diagnostic-only.
        }
    }
}
