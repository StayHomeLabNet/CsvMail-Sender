using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class SendQueueService
{
    private readonly SmtpMailSender _smtpMailSender;
    private readonly SendSessionLogger _sessionLogger;
    private readonly SendRateLimiter _rateLimiter = new();
    private readonly ManualResetEventSlim _pauseHandle = new(true);
    private volatile bool _stopRequested;

    public SendQueueService(SmtpMailSender smtpMailSender, SendLogWriter logWriter)
    {
        _smtpMailSender = smtpMailSender;
        _sessionLogger = new SendSessionLogger(logWriter);
    }

    public event EventHandler<SendProgressChangedEventArgs>? ProgressChanged;
    public event EventHandler<SendCompletedEventArgs>? Completed;

    public void Pause() => _pauseHandle.Reset();

    public void Resume() => _pauseHandle.Set();

    public void Stop()
    {
        _stopRequested = true;
        _pauseHandle.Set();
    }

    public async Task StartAsync(
        IReadOnlyList<GeneratedMail> mails,
        SmtpSettings settings,
        SendCampaignInfo campaignInfo,
        int intervalSeconds,
        SendRateOptions rateOptions,
        SendErrorMode errorMode,
        CancellationToken cancellationToken)
    {
        _stopRequested = false;
        _pauseHandle.Set();
        _rateLimiter.Reset();

        var logFilePath = _sessionLogger.StartSession();

        var successCount = 0;
        var failedCount = 0;

        try
        {
            for (var index = 0; index < mails.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _pauseHandle.Wait(cancellationToken);

                var mail = mails[index];
                if (_stopRequested)
                {
                    break;
                }

                var status = MailSendStatus.Sending;
                var error = string.Empty;
                var countForRateLimit = false;

                OnProgressChanged(index + 1, mails.Count, mail, status, successCount, failedCount, logFilePath, 0);

                try
                {
                    if (!mail.IsValid)
                    {
                        throw new InvalidOperationException(mail.ErrorMessage);
                    }

                    countForRateLimit = true;
                    await _smtpMailSender.SendAsync(settings, mail, cancellationToken);
                    successCount++;
                    status = MailSendStatus.Success;
                }
                catch (OperationCanceledException)
                {
                    countForRateLimit = false;
                    _stopRequested = true;
                    failedCount++;
                    status = MailSendStatus.Failed;
                    error = "Sending stopped.";
                }
                catch (Exception ex)
                {
                    failedCount++;
                    status = MailSendStatus.Failed;
                    error = ex.Message;

                    if (errorMode == SendErrorMode.Stop)
                    {
                        _sessionLogger.Log(logFilePath, mail, campaignInfo, status, error);
                        if (countForRateLimit)
                        {
                            _rateLimiter.RegisterSendTiming(mail);
                        }

                        OnProgressChanged(index + 1, mails.Count, mail, status, successCount, failedCount, logFilePath, 0, string.Empty, error);
                        OnCompleted(logFilePath, successCount, failedCount, true);
                        return;
                    }
                }

                _sessionLogger.Log(logFilePath, mail, campaignInfo, status, error);
                if (countForRateLimit)
                {
                    _rateLimiter.RegisterSendTiming(mail);
                }

                var waitPlan = countForRateLimit && !_stopRequested && index < mails.Count - 1
                    ? _rateLimiter.CalculateWaitPlan(mails[index + 1], intervalSeconds, rateOptions)
                    : SendWaitPlan.None;

                OnProgressChanged(index + 1, mails.Count, mail, status, successCount, failedCount, logFilePath, waitPlan.Seconds, waitPlan.Reason, error);

                if ((status == MailSendStatus.Failed && errorMode == SendErrorMode.Stop) || _stopRequested)
                {
                    break;
                }

                if (index < mails.Count - 1 && waitPlan.Seconds > 0)
                {
                    for (var remaining = waitPlan.Seconds; remaining > 0; remaining--)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        _pauseHandle.Wait(cancellationToken);
                        if (_stopRequested)
                        {
                            break;
                        }

                        OnProgressChanged(index + 1, mails.Count, mail, status, successCount, failedCount, logFilePath, remaining, waitPlan.Reason);
                        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            _stopRequested = true;
        }

        OnCompleted(logFilePath, successCount, failedCount, false);
    }

    private void OnProgressChanged(
        int currentIndex,
        int totalCount,
        GeneratedMail currentMail,
        MailSendStatus status,
        int successCount,
        int failedCount,
        string logFilePath,
        int countdownSeconds,
        string countdownReason = "",
        string error = "")
    {
        ProgressChanged?.Invoke(this, new SendProgressChangedEventArgs(
            currentIndex,
            totalCount,
            currentMail,
            status,
            successCount,
            failedCount,
            totalCount - successCount - failedCount,
            countdownSeconds,
            countdownReason,
            logFilePath,
            error));
    }

    private void OnCompleted(string logFilePath, int successCount, int failedCount, bool stoppedByError)
    {
        Completed?.Invoke(this, new SendCompletedEventArgs(logFilePath, successCount, failedCount, stoppedByError || _stopRequested));
    }
}

public sealed record SendProgressChangedEventArgs(
    int CurrentIndex,
    int TotalCount,
    GeneratedMail CurrentMail,
    MailSendStatus Status,
    int SuccessCount,
    int FailedCount,
    int PendingCount,
    int CountdownSeconds,
    string CountdownReason,
    string LogFilePath,
    string ErrorMessage);

public sealed record SendCompletedEventArgs(
    string LogFilePath,
    int SuccessCount,
    int FailedCount,
    bool WasStopped);
