using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class SendQueueService : IDisposable
{
    private readonly SmtpMailSender _smtpMailSender;
    private readonly SendSessionLogger _sessionLogger;
    private readonly SendRateLimiter _rateLimiter = new();
    private readonly ManualResetEventSlim _pauseHandle = new(true);
    private volatile bool _stopRequested;
    private bool _disposed;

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

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stopRequested = true;
        _pauseHandle.Set();
        _pauseHandle.Dispose();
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

        var logFilePath = string.Empty;
        var successCount = 0;
        var failedCount = 0;
        var stoppedByError = false;
        var fatalErrorMessage = string.Empty;

        try
        {
            logFilePath = _sessionLogger.StartSession();
            await using var batchSession = _smtpMailSender.BeginBatchSession().ConfigureAwait(false);

            for (var index = 0; index < mails.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _pauseHandle.Wait(cancellationToken);

                var mail = mails[index];
                if (_stopRequested)
                {
                    break;
                }

                if (mail.IsValid)
                {
                    var preSendWait = _rateLimiter.CalculateWaitPlan(mail, intervalSeconds, rateOptions);
                    if (preSendWait.Seconds > 0)
                    {
                        await WaitCountdownAsync(
                            index + 1,
                            mails.Count,
                            mail,
                            MailSendStatus.Pending,
                            successCount,
                            failedCount,
                            logFilePath,
                            preSendWait,
                            cancellationToken).ConfigureAwait(false);
                        if (_stopRequested)
                        {
                            break;
                        }
                    }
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
                    await _smtpMailSender.SendAsync(settings, mail, cancellationToken).ConfigureAwait(false);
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
                        stoppedByError = true;
                        return;
                    }
                }

                _sessionLogger.Log(logFilePath, mail, campaignInfo, status, error);
                if (countForRateLimit)
                {
                    _rateLimiter.RegisterSendTiming(mail);
                }

                var nextValidMail = FindNextValidMail(mails, index + 1);
                var waitPlan = countForRateLimit && !_stopRequested && nextValidMail is not null
                    ? _rateLimiter.CalculateWaitPlan(nextValidMail, intervalSeconds, rateOptions)
                    : SendWaitPlan.None;

                OnProgressChanged(index + 1, mails.Count, mail, status, successCount, failedCount, logFilePath, waitPlan.Seconds, waitPlan.Reason, error);

                if ((status == MailSendStatus.Failed && errorMode == SendErrorMode.Stop) || _stopRequested)
                {
                    stoppedByError |= status == MailSendStatus.Failed && errorMode == SendErrorMode.Stop;
                    break;
                }

                if (nextValidMail is not null && waitPlan.Seconds > 0)
                {
                    await WaitCountdownAsync(
                        index + 1,
                        mails.Count,
                        mail,
                        status,
                        successCount,
                        failedCount,
                        logFilePath,
                        waitPlan,
                        cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _stopRequested = true;
        }
        catch (Exception ex)
        {
            stoppedByError = true;
            fatalErrorMessage = ex.Message;
        }
        finally
        {
            OnCompleted(logFilePath, successCount, failedCount, stoppedByError, fatalErrorMessage);
        }
    }

    private static GeneratedMail? FindNextValidMail(IReadOnlyList<GeneratedMail> mails, int startIndex)
    {
        for (var i = startIndex; i < mails.Count; i++)
        {
            if (mails[i].IsValid)
            {
                return mails[i];
            }
        }

        return null;
    }

    private async Task WaitCountdownAsync(
        int currentIndex,
        int totalCount,
        GeneratedMail currentMail,
        MailSendStatus status,
        int successCount,
        int failedCount,
        string logFilePath,
        SendWaitPlan waitPlan,
        CancellationToken cancellationToken)
    {
        for (var remaining = waitPlan.Seconds; remaining > 0; remaining--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _pauseHandle.Wait(cancellationToken);
            if (_stopRequested)
            {
                break;
            }

            OnProgressChanged(currentIndex, totalCount, currentMail, status, successCount, failedCount, logFilePath, remaining, waitPlan.Reason);
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
        }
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

    private void OnCompleted(string logFilePath, int successCount, int failedCount, bool stoppedByError, string fatalErrorMessage = "")
    {
        Completed?.Invoke(this, new SendCompletedEventArgs(logFilePath, successCount, failedCount, stoppedByError || _stopRequested, fatalErrorMessage));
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
    bool WasStopped,
    string FatalErrorMessage = "");
