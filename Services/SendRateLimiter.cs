using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class SendRateLimiter
{
    private readonly Queue<DateTime> _recentSendTimesUtc = new();
    private readonly Dictionary<string, DateTime> _lastSendByDomainUtc = new(StringComparer.OrdinalIgnoreCase);

    public void Reset()
    {
        _recentSendTimesUtc.Clear();
        _lastSendByDomainUtc.Clear();
    }

    public void RegisterSendTiming(GeneratedMail mail)
    {
        var nowUtc = DateTime.UtcNow;
        _recentSendTimesUtc.Enqueue(nowUtc);
        TrimRecentSendTimes(nowUtc);

        var domain = GetDomain(mail.ToAddress);
        if (!string.IsNullOrWhiteSpace(domain))
        {
            _lastSendByDomainUtc[domain] = nowUtc;
        }
    }

    public SendWaitPlan CalculateWaitPlan(GeneratedMail nextMail, int intervalSeconds, SendRateOptions rateOptions)
    {
        var nowUtc = DateTime.UtcNow;
        TrimRecentSendTimes(nowUtc);

        var baseWaitSeconds = Math.Max(0, intervalSeconds);
        var perMinuteWaitSeconds = CalculatePerMinuteWaitSeconds(nowUtc, rateOptions.MaxPerMinute);
        var sameDomainWaitSeconds = CalculateSameDomainWaitSeconds(nowUtc, nextMail.ToAddress, rateOptions.SameDomainWaitSeconds);
        var waitSeconds = Math.Max(baseWaitSeconds, Math.Max(perMinuteWaitSeconds, sameDomainWaitSeconds));

        if (waitSeconds <= 0)
        {
            return SendWaitPlan.None;
        }

        var reasons = new List<string>();
        if (baseWaitSeconds > 0 && waitSeconds == baseWaitSeconds)
        {
            reasons.Add("interval");
        }

        if (perMinuteWaitSeconds > 0 && waitSeconds == perMinuteWaitSeconds)
        {
            reasons.Add("per-minute limit");
        }

        if (sameDomainWaitSeconds > 0 && waitSeconds == sameDomainWaitSeconds)
        {
            reasons.Add("same-domain wait");
        }

        return new SendWaitPlan(waitSeconds, reasons.Count == 0 ? "rate control" : string.Join(" + ", reasons));
    }

    private int CalculatePerMinuteWaitSeconds(DateTime nowUtc, int maxPerMinute)
    {
        if (maxPerMinute <= 0)
        {
            return 0;
        }

        if (_recentSendTimesUtc.Count < maxPerMinute)
        {
            return 0;
        }

        var oldestRelevant = _recentSendTimesUtc.Peek();
        var remaining = TimeSpan.FromMinutes(1) - (nowUtc - oldestRelevant);
        return remaining > TimeSpan.Zero ? (int)Math.Ceiling(remaining.TotalSeconds) : 0;
    }

    private int CalculateSameDomainWaitSeconds(DateTime nowUtc, string nextToAddress, int sameDomainWaitSeconds)
    {
        if (sameDomainWaitSeconds <= 0)
        {
            return 0;
        }

        var nextDomain = GetDomain(nextToAddress);
        if (string.IsNullOrWhiteSpace(nextDomain) ||
            !_lastSendByDomainUtc.TryGetValue(nextDomain, out var lastSentAtUtc))
        {
            return 0;
        }

        var remaining = TimeSpan.FromSeconds(sameDomainWaitSeconds) - (nowUtc - lastSentAtUtc);
        return remaining > TimeSpan.Zero ? (int)Math.Ceiling(remaining.TotalSeconds) : 0;
    }

    private void TrimRecentSendTimes(DateTime nowUtc)
    {
        while (_recentSendTimesUtc.Count > 0 && nowUtc - _recentSendTimesUtc.Peek() >= TimeSpan.FromMinutes(1))
        {
            _recentSendTimesUtc.Dequeue();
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

internal sealed record SendWaitPlan(int Seconds, string Reason)
{
    public static SendWaitPlan None => new(0, string.Empty);
}
