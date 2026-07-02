using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class SendFinalSummaryBuilder
{
    private static readonly HashSet<string> DuplicateCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Duplicate Mail",
        "Duplicate Email Across CSV",
        "Previously Sent Duplicate"
    };

    private readonly PreflightCheckService _preflightCheckService;

    public SendFinalSummaryBuilder()
        : this(new PreflightCheckService())
    {
    }

    public SendFinalSummaryBuilder(PreflightCheckService preflightCheckService)
    {
        _preflightCheckService = preflightCheckService;
    }

    public SendFinalSummary Build(IReadOnlyList<GeneratedMail> mails)
    {
        var preflightResult = _preflightCheckService.Analyze(mails);
        var topDomains = mails
            .Select(mail => GetDomain(mail.ToAddress))
            .Where(domain => !string.IsNullOrWhiteSpace(domain))
            .GroupBy(domain => domain, StringComparer.OrdinalIgnoreCase)
            .Select(group => new SendDomainSummary(group.Key, group.Count()))
            .OrderByDescending(domain => domain.Count)
            .ThenBy(domain => domain.Domain, StringComparer.CurrentCultureIgnoreCase)
            .Take(5)
            .ToList();

        return new SendFinalSummary(
            mails.Count,
            topDomains,
            mails.Count(mail => mail.AttachmentPaths.Count == 0),
            preflightResult.Issues.Count(issue => DuplicateCategories.Contains(issue.Category)),
            preflightResult.Issues.Count(issue => string.Equals(issue.Severity, "Error", StringComparison.OrdinalIgnoreCase)),
            preflightResult.Issues.Count(issue => string.Equals(issue.Severity, "Warning", StringComparison.OrdinalIgnoreCase)),
            preflightResult.Issues);
    }

    private static string GetDomain(string address)
    {
        var atIndex = address.LastIndexOf('@');
        return atIndex >= 0 && atIndex < address.Length - 1
            ? address[(atIndex + 1)..].Trim().ToLowerInvariant()
            : string.Empty;
    }
}

public sealed class SendFinalSummary
{
    public SendFinalSummary(
        int totalSendCount,
        IReadOnlyList<SendDomainSummary> topDomains,
        int noAttachmentCount,
        int duplicateIssueCount,
        int errorIssueCount,
        int warningIssueCount,
        IReadOnlyList<PreflightIssue> issues)
    {
        TotalSendCount = totalSendCount;
        TopDomains = topDomains;
        NoAttachmentCount = noAttachmentCount;
        DuplicateIssueCount = duplicateIssueCount;
        ErrorIssueCount = errorIssueCount;
        WarningIssueCount = warningIssueCount;
        Issues = issues;
        BlockingIssues = issues
            .Where(issue => string.Equals(issue.Severity, "Error", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public int TotalSendCount { get; }
    public IReadOnlyList<SendDomainSummary> TopDomains { get; }
    public int NoAttachmentCount { get; }
    public int DuplicateIssueCount { get; }
    public int ErrorIssueCount { get; }
    public int WarningIssueCount { get; }
    public IReadOnlyList<PreflightIssue> Issues { get; }
    public IReadOnlyList<PreflightIssue> BlockingIssues { get; }

    public int AttachmentlessCount => NoAttachmentCount;
    public int DuplicateCount => DuplicateIssueCount;
    public int ErrorCount => ErrorIssueCount;
    public int WarningCount => WarningIssueCount;
}

public sealed record SendDomainSummary(string Domain, int Count);
