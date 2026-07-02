using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed partial class PreflightCheckService
{
    private readonly SendHistoryStore _sendHistoryStore;

    public PreflightCheckService()
        : this(new SendHistoryStore())
    {
    }

    public PreflightCheckService(SendHistoryStore sendHistoryStore)
    {
        _sendHistoryStore = sendHistoryStore;
    }

    public PreflightCheckResult Analyze(IReadOnlyList<GeneratedMail> mails)
    {
        var issues = new List<PreflightIssue>();
        var sendHistory = _sendHistoryStore.LoadAll();

        foreach (var mail in mails)
        {
            AddRowLevelIssues(issues, mail);
        }

        AddDuplicateMailIssues(issues, mails);
        AddDuplicateEmailAcrossCsvIssues(issues, mails);
        AddPreviouslySentDuplicateIssues(issues, mails, sendHistory);
        AddSameDomainIssues(issues, mails);
        AddAllSameContentIssue(issues, mails);

        return new PreflightCheckResult(mails.Count, issues);
    }

}

public sealed class PreflightCheckResult
{
    public PreflightCheckResult(int totalMailCount, IReadOnlyList<PreflightIssue> issues)
    {
        TotalMailCount = totalMailCount;
        Issues = issues;
    }

    public int TotalMailCount { get; }
    public IReadOnlyList<PreflightIssue> Issues { get; }
}

public sealed record PreflightIssue(
    string Severity,
    string Category,
    string RowLabel,
    string Target,
    string Details,
    string CauseColumn = "",
    string FixSuggestion = "");
