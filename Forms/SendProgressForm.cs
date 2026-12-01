using System.Text;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class SendProgressForm : Form
{
    private const int ProgressSummaryHeight = 210;

    private readonly IReadOnlyList<GeneratedMail> _mails;
    private readonly SmtpSettings _settings;
    private readonly SendCampaignInfo _campaignInfo;
    private readonly int _intervalSeconds;
    private readonly SendRateOptions _rateOptions;
    private readonly SendErrorMode _errorMode;
    private readonly SendLogOptions _logOptions;

    private readonly Label _lblProgressText = new() { AutoSize = true };
    private readonly ProgressBar _progressBar = new() { Dock = DockStyle.Top, Height = 24 };
    private readonly Label _lblCurrentEmail = new() { AutoSize = true };
    private readonly Label _lblCountdown = new() { AutoSize = true };
    private readonly Label _lblEstimatedTotal = new() { AutoSize = true };
    private readonly Label _lblEstimatedRemaining = new() { AutoSize = true };
    private readonly Label _lblEstimatedCompletion = new() { AutoSize = true };
    private readonly Label _lblSuccess = new() { AutoSize = true };
    private readonly Label _lblFailed = new() { AutoSize = true };
    private readonly Label _lblPending = new() { AutoSize = true };
    private readonly DataGridView _dgv = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };
    private readonly Button _btnPauseResume = new() { Text = "Pause" };
    private readonly Button _btnStop = new() { Text = "Stop" };
    private readonly Button _btnRetryFailed = new() { Text = "Retry Failed", Enabled = false };
    private readonly Button _btnExportResults = new() { Text = "Export Results", Enabled = false };
    private readonly Button _btnOpenLog = new() { Text = "Open Log", Enabled = false };
    private readonly Button _btnClose = new() { Text = "Close", Enabled = false };
    private readonly SendQueueService _sendQueueService;
    private readonly CancellationTokenSource _cts = new();
    private readonly Dictionary<int, DateTime> _sendStartedAtUtc = new();
    private readonly List<double> _sendDurationsSeconds = [];
    private readonly HashSet<int> _succeededRowNumbers = [];
    private string? _logFilePath;
    private bool _isPaused;
    private bool _ctsDisposed;
    private bool _completedHandled;

    public IReadOnlySet<int> SucceededRowNumbers => _succeededRowNumbers;

    public SendProgressForm(IReadOnlyList<GeneratedMail> mails, SmtpSettings settings, SendCampaignInfo campaignInfo, int intervalSeconds, SendRateOptions rateOptions, SendErrorMode errorMode, SendLogOptions? logOptions = null)
    {
        _mails = mails;
        _settings = settings;
        _campaignInfo = CloneCampaignInfo(campaignInfo);
        _intervalSeconds = intervalSeconds;
        _rateOptions = rateOptions;
        _errorMode = errorMode;
        _logOptions = CloneLogOptions(logOptions ?? new SendLogOptions());

        Text = "Sending";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(980, 600);

        _sendQueueService = new SendQueueService(new SmtpMailSender(), new SendLogWriter(_logOptions));
        _sendQueueService.ProgressChanged += (_, args) =>
        {
            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(new Action(() => UpdateProgress(args)));
            }
        };
        _sendQueueService.Completed += (_, args) =>
        {
            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(new Action(() => Complete(args)));
            }
        };

        _dgv.Columns.Add("RowNumber", "Row");
        _dgv.Columns.Add("ToAddress", "To");
        _dgv.Columns.Add("Subject", "Subject");
        _dgv.Columns.Add("Status", "Status");
        _dgv.Columns.Add("Error", "Failure Reason");

        foreach (var mail in mails)
        {
            _dgv.Rows.Add(mail.RowNumber, mail.ToAddress, mail.Subject, LocalizationService.T("Pending"), string.Empty);
        }

        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 8,
            Padding = new Padding(0)
        };
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        topPanel.Controls.Add(_lblProgressText);
        topPanel.Controls.Add(_progressBar);
        topPanel.Controls.Add(_lblCurrentEmail);
        topPanel.Controls.Add(_lblCountdown);
        topPanel.Controls.Add(_lblEstimatedTotal);
        topPanel.Controls.Add(_lblEstimatedRemaining);
        topPanel.Controls.Add(_lblEstimatedCompletion);

        var countPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 6, 0, 0)
        };
        countPanel.Controls.Add(_lblSuccess);
        countPanel.Controls.Add(_lblFailed);
        countPanel.Controls.Add(_lblPending);
        topPanel.Controls.Add(countPanel);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0)
        };
        UiStyle.ApplyButtonStyle(_btnPauseResume, _btnStop, _btnRetryFailed, _btnExportResults, _btnOpenLog, _btnClose);
        buttonPanel.Controls.Add(_btnClose);
        buttonPanel.Controls.Add(_btnOpenLog);
        buttonPanel.Controls.Add(_btnExportResults);
        buttonPanel.Controls.Add(_btnRetryFailed);
        buttonPanel.Controls.Add(_btnStop);
        buttonPanel.Controls.Add(_btnPauseResume);

        _btnPauseResume.Click += (_, _) =>
        {
            _isPaused = !_isPaused;
            if (_isPaused)
            {
                _sendQueueService.Pause();
                _btnPauseResume.Text = LocalizationService.T("Resume");
            }
            else
            {
                _sendQueueService.Resume();
                _btnPauseResume.Text = LocalizationService.T("Pause");
            }
        };

        _btnStop.Click += (_, _) =>
        {
            _sendQueueService.Stop();
            if (!_ctsDisposed)
            {
                try
                {
                    _cts.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
            }

            _btnStop.Enabled = false;
        };

        _btnOpenLog.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_logFilePath) && File.Exists(_logFilePath))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _logFilePath,
                    UseShellExecute = true
                });
            }
        };

        _btnRetryFailed.Click += (_, _) => RetryFailedMails();
        _btnExportResults.Click += (_, _) => ExportResultsCsv();
        _btnClose.Click += (_, _) => Close();

        FormClosing += (_, e) =>
        {
            if (!_btnClose.Enabled)
            {
                e.Cancel = true;
            }
        };

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, ProgressSummaryHeight));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.Controls.Add(UiStyle.CreateTitledCard("Send Progress", topPanel), 0, 0);
        rootLayout.Controls.Add(UiStyle.CreateTitledCard("Send Results", _dgv), 0, 1);
        rootLayout.Controls.Add(buttonPanel, 0, 2);

        Controls.Add(rootLayout);
        UiStyle.ApplyFormTheme(this);
        UpdateEstimatedTotal();

        Shown += async (_, _) =>
        {
            try
            {
                await _sendQueueService.StartAsync(mails, settings, _campaignInfo, intervalSeconds, rateOptions, errorMode, _cts.Token);
            }
            catch (Exception ex)
            {
                Complete(new SendCompletedEventArgs(_logFilePath ?? string.Empty, _succeededRowNumbers.Count, mails.Count - _succeededRowNumbers.Count, true, ex.Message));
            }
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeCts();
            _sendQueueService.Dispose();
        }

        base.Dispose(disposing);
    }

    private void DisposeCts()
    {
        if (_ctsDisposed)
        {
            return;
        }

        _ctsDisposed = true;
        _cts.Dispose();
    }

    private void UpdateProgress(SendProgressChangedEventArgs args)
    {
        if (args.Status == MailSendStatus.Success)
        {
            _succeededRowNumbers.Add(args.CurrentMail.RowNumber);
        }

        _logFilePath = args.LogFilePath;
        _progressBar.Maximum = Math.Max(1, args.TotalCount);
        _progressBar.Value = Math.Clamp(args.CurrentIndex, 0, _progressBar.Maximum);
        _lblProgressText.Text = $"{LocalizationService.T("Progress")}: {args.CurrentIndex} / {args.TotalCount}";
        _lblCurrentEmail.Text = $"{LocalizationService.T("Current")}: {args.CurrentMail.ToAddress}";
        _lblCountdown.Text = args.CountdownSeconds > 0
            ? string.IsNullOrWhiteSpace(args.CountdownReason)
                ? $"{LocalizationService.T("Next send in")}: {args.CountdownSeconds}s"
                : $"{LocalizationService.T("Next send in")}: {args.CountdownSeconds}s ({args.CountdownReason})"
            : string.Empty;
        TrackSendDuration(args);
        var remainingSeconds = EstimateRemainingSeconds(args);
        _lblEstimatedRemaining.Text = $"{LocalizationService.T("Estimated remaining")}: {SendDurationEstimator.FormatDuration(remainingSeconds)}";
        _lblEstimatedCompletion.Text = $"{LocalizationService.T("Estimated completion")}: {FormatEstimatedCompletion(DateTime.Now, remainingSeconds)}";
        _lblSuccess.Text = $"{LocalizationService.T("Success")}: {args.SuccessCount}";
        _lblFailed.Text = $"{LocalizationService.T("Failed")}: {args.FailedCount}";
        _lblPending.Text = $"{LocalizationService.T("Pending")}: {args.PendingCount}";

        var row = _dgv.Rows.Cast<DataGridViewRow>()
            .FirstOrDefault(item => Convert.ToInt32(item.Cells[0].Value) == args.CurrentMail.RowNumber);
        if (row is null)
        {
            return;
        }

        row.Cells[2].Value = args.CurrentMail.Subject;
        row.Cells[3].Value = args.Status switch
        {
            MailSendStatus.Sending => LocalizationService.T("Sending"),
            MailSendStatus.Success => LocalizationService.T("Success"),
            MailSendStatus.Failed => LocalizationService.T("Failed"),
            MailSendStatus.Pending => LocalizationService.T("Pending"),
            _ => args.Status.ToString()
        };
        row.Cells[4].Value = LocalizationService.UserMessage(args.ErrorMessage);
        ApplyRowStyle(row, args.Status);
    }

    private void Complete(SendCompletedEventArgs args)
    {
        if (_completedHandled)
        {
            return;
        }

        _completedHandled = true;
        DisposeCts();
        _logFilePath = args.LogFilePath;
        _btnPauseResume.Enabled = false;
        _btnStop.Enabled = false;
        _btnOpenLog.Enabled = !string.IsNullOrWhiteSpace(_logFilePath) && File.Exists(_logFilePath);
        _btnExportResults.Enabled = true;
        _btnRetryFailed.Enabled = GetFailedMails().Count > 0;
        _btnClose.Enabled = true;
        _lblCountdown.Text = string.Empty;
        UpdateEstimatedTotal();
        _lblEstimatedRemaining.Text = $"{LocalizationService.T("Estimated remaining")}: 00:00";
        _lblEstimatedCompletion.Text = $"{LocalizationService.T("Estimated completion")}: {DateTime.Now:yyyy-MM-dd HH:mm}";

        if (!string.IsNullOrWhiteSpace(args.FatalErrorMessage))
        {
            MessageBox.Show(
                $"{LocalizationService.T("Sending stopped.")}{Environment.NewLine}{args.FatalErrorMessage}{Environment.NewLine}{LocalizationService.T("Success")}: {args.SuccessCount}, {LocalizationService.T("Failed")}: {args.FailedCount}",
                LocalizationService.T("Send Result"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        var message = args.WasStopped
            ? $"{LocalizationService.T("Sending stopped.")} {LocalizationService.T("Success")}: {args.SuccessCount}, {LocalizationService.T("Failed")}: {args.FailedCount}"
            : $"{LocalizationService.T("Sending completed.")} {LocalizationService.T("Success")}: {args.SuccessCount}, {LocalizationService.T("Failed")}: {args.FailedCount}";

        MessageBox.Show(message, LocalizationService.T("Send Result"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ApplyRowStyle(DataGridViewRow row, MailSendStatus status)
    {
        row.DefaultCellStyle.BackColor = status switch
        {
            MailSendStatus.Success => UiStyle.SuccessSurface,
            MailSendStatus.Failed => UiStyle.ErrorSurface,
            MailSendStatus.Sending => UiStyle.WarningSurface,
            _ => UiStyle.Surface
        };
    }

    private int EstimateRemainingSeconds(SendProgressChangedEventArgs args)
    {
        var skipCount = args.Status == MailSendStatus.Pending
            ? Math.Max(0, args.CurrentIndex - 1)
            : Math.Min(args.CurrentIndex, _mails.Count);
        var nextMails = _mails
            .Skip(skipCount)
            .ToList();
        return args.CountdownSeconds + SendDurationEstimator.EstimateTotalSeconds(
            nextMails,
            _intervalSeconds,
            _rateOptions,
            EstimateSendOperationSeconds(args));
    }

    private void UpdateEstimatedTotal()
    {
        var estimatedSeconds = SendDurationEstimator.EstimateTotalSeconds(_mails, _intervalSeconds, _rateOptions);
        _lblEstimatedTotal.Text = $"{LocalizationService.T("Estimated send time")}: {SendDurationEstimator.FormatDuration(estimatedSeconds)}";
        _lblEstimatedCompletion.Text = $"{LocalizationService.T("Estimated completion")}: {FormatEstimatedCompletion(DateTime.Now, estimatedSeconds)}";
    }

    private static string FormatEstimatedCompletion(DateTime startAt, int estimatedSeconds)
    {
        return startAt.AddSeconds(Math.Max(0, estimatedSeconds)).ToString("yyyy-MM-dd HH:mm");
    }

    private int EstimateSendOperationSeconds(SendProgressChangedEventArgs args)
    {
        if (_sendDurationsSeconds.Count == 0)
        {
            return SendDurationEstimator.DefaultSendOperationSeconds;
        }

        return Math.Max(
            1,
            (int)Math.Round(_sendDurationsSeconds.Average(), MidpointRounding.AwayFromZero));
    }

    private void TrackSendDuration(SendProgressChangedEventArgs args)
    {
        var key = args.CurrentMail.RowNumber;
        if (args.Status == MailSendStatus.Sending)
        {
            _sendStartedAtUtc.TryAdd(key, DateTime.UtcNow);
            return;
        }

        if (args.Status is not (MailSendStatus.Success or MailSendStatus.Failed) ||
            !_sendStartedAtUtc.Remove(key, out var startedAtUtc))
        {
            return;
        }

        _sendDurationsSeconds.Add(Math.Max(0.1, (DateTime.UtcNow - startedAtUtc).TotalSeconds));
    }

    private List<GeneratedMail> GetFailedMails()
    {
        var failedRows = _dgv.Rows.Cast<DataGridViewRow>()
            .Where(row => string.Equals(LocalizationService.ToEnglish(Convert.ToString(row.Cells[3].Value) ?? string.Empty), "Failed", StringComparison.OrdinalIgnoreCase))
            .Select(row => Convert.ToInt32(row.Cells[0].Value))
            .ToHashSet();

        return _mails.Where(mail => failedRows.Contains(mail.RowNumber)).ToList();
    }

    private void RetryFailedMails()
    {
        var failedMails = GetFailedMails();
        if (failedMails.Count == 0)
        {
            MessageBox.Show(LocalizationService.T("There are no failed mails to retry."), LocalizationService.T("Retry Failed"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var retryForm = new SendProgressForm(failedMails, _settings, _campaignInfo, _intervalSeconds, _rateOptions, _errorMode, _logOptions);
        retryForm.ShowDialog(this);

        if (retryForm.SucceededRowNumbers.Count > 0)
        {
            foreach (var row in _dgv.Rows.Cast<DataGridViewRow>())
            {
                var rowNumber = Convert.ToInt32(row.Cells[0].Value);
                if (retryForm.SucceededRowNumbers.Contains(rowNumber))
                {
                    _succeededRowNumbers.Add(rowNumber);
                    row.Cells[3].Value = LocalizationService.T("Success");
                    row.Cells[4].Value = string.Empty;
                    ApplyRowStyle(row, MailSendStatus.Success);
                }
            }

            RefreshCountsFromGrid();
            _btnRetryFailed.Enabled = GetFailedMails().Count > 0;
        }
    }

    private void RefreshCountsFromGrid()
    {
        var successCount = 0;
        var failedCount = 0;
        var pendingCount = 0;
        foreach (var row in _dgv.Rows.Cast<DataGridViewRow>())
        {
            var statusEn = LocalizationService.ToEnglish(Convert.ToString(row.Cells[3].Value) ?? string.Empty);
            if (string.Equals(statusEn, "Success", StringComparison.OrdinalIgnoreCase))
            {
                successCount++;
            }
            else if (string.Equals(statusEn, "Failed", StringComparison.OrdinalIgnoreCase))
            {
                failedCount++;
            }
            else
            {
                pendingCount++;
            }
        }

        _lblSuccess.Text = $"{LocalizationService.T("Success")}: {successCount}";
        _lblFailed.Text = $"{LocalizationService.T("Failed")}: {failedCount}";
        _lblPending.Text = $"{LocalizationService.T("Pending")}: {pendingCount}";
    }

    private void ExportResultsCsv()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files|*.csv|All files|*.*",
            FileName = $"send_results_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var lines = new List<string>
        {
            "\"Row\",\"To\",\"Subject\",\"Status\",\"Failure Reason\""
        };

        foreach (var row in _dgv.Rows.Cast<DataGridViewRow>())
        {
            lines.Add(string.Join(",",
                CsvExportUtil.EscapeCell(Convert.ToString(row.Cells[0].Value)),
                CsvExportUtil.EscapeCell(Convert.ToString(row.Cells[1].Value)),
                CsvExportUtil.EscapeCell(Convert.ToString(row.Cells[2].Value)),
                CsvExportUtil.EscapeCell(Convert.ToString(row.Cells[3].Value)),
                CsvExportUtil.EscapeCell(Convert.ToString(row.Cells[4].Value))));
        }

        File.WriteAllLines(dialog.FileName, lines, Encoding.UTF8);
        MessageBox.Show(LocalizationService.T("Results exported."), LocalizationService.T("Export Results"), MessageBoxButtons.OK, MessageBoxIcon.Information);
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

    private static SendLogOptions CloneLogOptions(SendLogOptions options)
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
