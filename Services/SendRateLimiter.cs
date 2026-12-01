using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class SendRateLimiter
{
    private readonly List<DateTime> _recentSendTimesUtc = [];
    private readonly Dictionary<string, DateTime> _lastSendByDomainUtc = new(StringComparer.OrdinalIgnoreCase);
    private DateTime? _lastSendUtc;

    public void Reset()
    {
        _recentSendTimesUtc.Clear();
        _lastSendByDomainUtc.Clear();
        _lastSendUtc = null;
    }

    public void RegisterSendTiming(GeneratedMail mail)
    {
        var nowUtc = DateTime.UtcNow;
        _lastSendUtc = nowUtc;
        _recentSendTimesUtc.Add(nowUtc);
        TrimRecentSendTimes(nowUtc);

        var domain = GetDomain(mail.ToAddress);
        if (!string.IsNullOrWhiteSpace(domain))
        {
            _lastSendByDomainUtc[domain] = nowUtc;
        }
    }

    public SendWaitPlan CalculateWaitPlan(GeneratedMail nextMail, int intervalSeconds, SendRateOptions rateOptions)
    {
        if (_lastSendUtc is null)
        {
            return SendWaitPlan.None;
        }

        var nowUtc = DateTime.UtcNow;
        TrimRecentSendTimes(nowUtc);

        var baseWaitSeconds = CalculateIntervalWaitSeconds(nowUtc, intervalSeconds);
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

    private int CalculateIntervalWaitSeconds(DateTime nowUtc, int intervalSeconds)
    {
        if (intervalSeconds <= 0 || _lastSendUtc is null)
        {
            return 0;
        }

        var remaining = TimeSpan.FromSeconds(intervalSeconds) - (nowUtc - _lastSendUtc.Value);
        return remaining > TimeSpan.Zero ? (int)Math.Ceiling(remaining.TotalSeconds) : 0;
    }

    private int CalculatePerMinuteWaitSeconds(DateTime nowUtc, int maxPerMinute)
    {
        if (maxPerMinute <= 0 || _recentSendTimesUtc.Count < maxPerMinute)
        {
            return 0;
        }

        var windowBoundaryIndex = _recentSendTimesUtc.Count - maxPerMinute;
        var oldestRelevant = _recentSendTimesUtc[windowBoundaryIndex];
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
        var removeCount = 0;
        while (removeCount < _recentSendTimesUtc.Count &&
               nowUtc - _recentSendTimesUtc[removeCount] >= TimeSpan.FromMinutes(1))
        {
            removeCount++;
        }

        if (removeCount > 0)
        {
            _recentSendTimesUtc.RemoveRange(0, removeCount);
        }
    }

    private static string GetDomain(string address)
    {
        return EmailValidatorDomainHelper(address);
    }

    private static string EmailValidatorDomainHelper(string address)
    {
        if (MimeKit.MailboxAddress.TryParse(address, out var mailbox) && !string.IsNullOrWhiteSpace(mailbox.Address))
        {
            address = mailbox.Address;
        }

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
