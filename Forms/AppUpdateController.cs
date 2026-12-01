using CsvMailSender.Models;
using CsvMailSender.Services;

namespace CsvMailSender.Forms;

internal sealed class AppUpdateController : IDisposable
{
    private readonly Form _owner;
    private readonly AppUpdateService _updateService = new();
    private readonly Func<AppSettings> _getSettings;
    private readonly Action _saveSettings;
    private readonly Func<bool> _hasUnsavedDraft;
    private readonly Action _saveDraftIfNeeded;
    private readonly Action<AppUpdateInfo?, AppUpdateDownloadResult?> _onBannerStateChanged;

    private readonly System.Windows.Forms.Timer _startupDelayTimer = new() { Interval = 2500 };
    private readonly System.Windows.Forms.Timer _periodicCheckTimer = new() { Interval = 60_000 };

    private AppUpdateInfo? _latestInfo;
    private AppUpdateDownloadResult? _downloadedUpdate;
    private string? _autoDownloadedVersion;
    private bool _isChecking;
    private bool _disposed;

    public AppUpdateController(
        Form owner,
        Func<AppSettings> getSettings,
        Action saveSettings,
        Func<bool> hasUnsavedDraft,
        Action saveDraftIfNeeded,
        Action<AppUpdateInfo?, AppUpdateDownloadResult?> onBannerStateChanged)
    {
        _owner = owner;
        _getSettings = getSettings;
        _saveSettings = saveSettings;
        _hasUnsavedDraft = hasUnsavedDraft;
        _saveDraftIfNeeded = saveDraftIfNeeded;
        _onBannerStateChanged = onBannerStateChanged;

        _startupDelayTimer.Tick += async (_, _) =>
        {
            _startupDelayTimer.Stop();
            await CheckSilentlyAsync();
        };

        _periodicCheckTimer.Tick += async (_, _) =>
        {
            var settings = _getSettings();
            if (AppUpdateService.ShouldTriggerPeriodicCheck(
                settings.CheckUpdatesOnStartup,
                settings.UpdateCheckIntervalHours,
                settings.LastUpdateCheckUtcMs,
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))
            {
                await CheckSilentlyAsync();
            }
        };
    }

    public AppUpdateInfo? LatestInfo => _latestInfo;
    public AppUpdateDownloadResult? DownloadedUpdate => _downloadedUpdate;

    public void StartBackgroundChecks()
    {
        if (_disposed)
        {
            return;
        }

        var settings = _getSettings();
        if (settings.CheckUpdatesOnStartup)
        {
            _startupDelayTimer.Start();
            if (settings.UpdateCheckIntervalHours > 0)
            {
                _periodicCheckTimer.Start();
            }
        }
    }

    public void OpenUpdateDialog()
    {
        using var form = new UpdateForm(
            _updateService,
            _latestInfo,
            _downloadedUpdate,
            _getSettings,
            _saveSettings,
            _hasUnsavedDraft,
            _saveDraftIfNeeded,
            info =>
            {
                _latestInfo = info;
                _onBannerStateChanged(_latestInfo, _downloadedUpdate);
            },
            downloaded =>
            {
                _downloadedUpdate = downloaded;
                _onBannerStateChanged(_latestInfo, _downloadedUpdate);
            },
            () => _owner.Close());

        form.ShowDialog(_owner);
    }

    public void ApplyPendingUpdateOnExitIfScheduled()
    {
        var pendingPath = _updateService.PendingUpdateOnExitPath;
        if (string.IsNullOrWhiteSpace(pendingPath) || !File.Exists(pendingPath))
        {
            return;
        }

        try
        {
            _updateService.LaunchDownloadedUpdateAndRestart(pendingPath, relaunch: false);
        }
        catch
        {
            // Do not block app exit if update launcher fails.
        }
    }

    private async Task CheckSilentlyAsync()
    {
        if (_isChecking || _disposed)
        {
            return;
        }

        _isChecking = true;
        try
        {
            var info = await _updateService.CheckForUpdatesAsync(CancellationToken.None);
            if (_disposed || !_owner.IsHandleCreated || _owner.IsDisposed)
            {
                return;
            }

            _latestInfo = info;
            var settings = _getSettings();
            settings.LastUpdateCheckUtcMs = info.CheckedAtUtc.ToUnixTimeMilliseconds();
            _saveSettings();

            if (info.HasUpdate &&
                !AppUpdateService.IsVersionSkipped(info.LatestVersion, settings.SkippedUpdateVersion))
            {
                _onBannerStateChanged(_latestInfo, _downloadedUpdate);

                if (settings.AutoUpdateEnabled &&
                    info.PrimaryAsset is not null &&
                    !string.Equals(_autoDownloadedVersion, info.LatestVersion, StringComparison.OrdinalIgnoreCase))
                {
                    _autoDownloadedVersion = info.LatestVersion;
                    try
                    {
                        _downloadedUpdate = await _updateService.DownloadUpdateAsync(info.PrimaryAsset, cancellationToken: CancellationToken.None);
                        if (!_disposed && _owner.IsHandleCreated && !_owner.IsDisposed)
                        {
                            _onBannerStateChanged(_latestInfo, _downloadedUpdate);
                        }
                    }
                    catch
                    {
                        // Silent background download failure can be retried manually in UpdateForm.
                    }
                }
            }
        }
        catch
        {
            // Background checks stay silent on network errors.
        }
        finally
        {
            _isChecking = false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _startupDelayTimer.Stop();
        _startupDelayTimer.Dispose();
        _periodicCheckTimer.Stop();
        _periodicCheckTimer.Dispose();
    }
}
