using CsvMailSender.Models;

namespace CsvMailSender.Services;

public static class SendDurationEstimator
{
    public const int DefaultSendOperationSeconds = 3;

    public static int EstimateWaitSeconds(IReadOnlyList<GeneratedMail> mails, int intervalSeconds, SendRateOptions rateOptions)
    {
        if (mails.Count <= 1)
        {
            return 0;
        }

        var timelineSeconds = 0;
        var recentSendTimes = new Queue<int>();
        var lastSendByDomain = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var maxPerMinute = Math.Max(0, rateOptions.MaxPerMinute);
        var sameDomainWaitSeconds = Math.Max(0, rateOptions.SameDomainWaitSeconds);
        var baseIntervalSeconds = Math.Max(0, intervalSeconds);

        for (var index = 0; index < mails.Count; index++)
        {
            RegisterSend(mails[index], timelineSeconds, recentSendTimes, lastSendByDomain);

            if (index >= mails.Count - 1)
            {
                continue;
            }

            var nextMail = mails[index + 1];
            var waitSeconds = Math.Max(
                baseIntervalSeconds,
                Math.Max(
                    CalculatePerMinuteWaitSeconds(timelineSeconds, recentSendTimes, maxPerMinute),
                    CalculateSameDomainWaitSeconds(timelineSeconds, lastSendByDomain, nextMail.ToAddress, sameDomainWaitSeconds)));

            timelineSeconds += waitSeconds;
        }

        return timelineSeconds;
    }

    public static int EstimateTotalSeconds(
        IReadOnlyList<GeneratedMail> mails,
        int intervalSeconds,
        SendRateOptions rateOptions,
        int sendOperationSeconds = DefaultSendOperationSeconds)
    {
        return EstimateWaitSeconds(mails, intervalSeconds, rateOptions) +
               Math.Max(0, sendOperationSeconds) * mails.Count;
    }

    public static string FormatDuration(int totalSeconds)
    {
        var safeSeconds = Math.Max(0, totalSeconds);
        var duration = TimeSpan.FromSeconds(safeSeconds);
        return duration.TotalHours >= 1
            ? $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}"
            : $"{duration.Minutes:00}:{duration.Seconds:00}";
    }

    private static void RegisterSend(
        GeneratedMail mail,
        int timelineSeconds,
        Queue<int> recentSendTimes,
        Dictionary<string, int> lastSendByDomain)
    {
        recentSendTimes.Enqueue(timelineSeconds);
        TrimRecentSendTimes(timelineSeconds, recentSendTimes);

        var domain = GetDomain(mail.ToAddress);
        if (!string.IsNullOrWhiteSpace(domain))
        {
            lastSendByDomain[domain] = timelineSeconds;
        }
    }

    private static int CalculatePerMinuteWaitSeconds(int timelineSeconds, Queue<int> recentSendTimes, int maxPerMinute)
    {
        if (maxPerMinute <= 0)
        {
            return 0;
        }

        TrimRecentSendTimes(timelineSeconds, recentSendTimes);
        if (recentSendTimes.Count < maxPerMinute)
        {
            return 0;
        }

        var oldestRelevant = recentSendTimes.Peek();
        return Math.Max(0, 60 - (timelineSeconds - oldestRelevant));
    }

    private static int CalculateSameDomainWaitSeconds(
        int timelineSeconds,
        Dictionary<string, int> lastSendByDomain,
        string nextToAddress,
        int sameDomainWaitSeconds)
    {
        if (sameDomainWaitSeconds <= 0)
        {
            return 0;
        }

        var nextDomain = GetDomain(nextToAddress);
        return !string.IsNullOrWhiteSpace(nextDomain) &&
               lastSendByDomain.TryGetValue(nextDomain, out var lastSentAt)
            ? Math.Max(0, sameDomainWaitSeconds - (timelineSeconds - lastSentAt))
            : 0;
    }

    private static void TrimRecentSendTimes(int timelineSeconds, Queue<int> recentSendTimes)
    {
        while (recentSendTimes.Count > 0 && timelineSeconds - recentSendTimes.Peek() >= 60)
        {
            recentSendTimes.Dequeue();
        }
    }

    private static string GetDomain(string address)
    {
        var atIndex = address.LastIndexOf('@');
        return atIndex >= 0 && atIndex < address.Length - 1
            ? address[(atIndex + 1)..].Trim()
            : string.Empty;
    }
}
