using System.Security.Cryptography;
using System.Text;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed partial class PreflightCheckService
{
    private const int SameDomainWarningMinimumCount = 5;

    private static void AddAllSameContentIssue(List<PreflightIssue> issues, IReadOnlyList<GeneratedMail> mails)
    {
        if (mails.Count <= 1)
        {
            return;
        }

        var validContent = mails
            .Where(mail => !string.IsNullOrWhiteSpace(mail.Subject) || !string.IsNullOrWhiteSpace(mail.Body))
            .ToList();
        if (validContent.Count <= 1)
        {
            return;
        }

        var first = validContent[0];
        var allSame = validContent.All(mail =>
            string.Equals(mail.Subject.Trim(), first.Subject.Trim(), StringComparison.Ordinal) &&
            string.Equals(NormalizeBody(mail.Body), NormalizeBody(first.Body), StringComparison.Ordinal));
        if (!allSame)
        {
            return;
        }

        issues.Add(new PreflightIssue(
            "Warning",
            "Same Content For All",
            JoinRows(validContent.Select(mail => mail.RowNumber).OrderBy(row => row)),
            string.Empty,
            "All generated mails have the same subject and body.",
            "Subject / Body",
            "Confirm this is intentional. If personalization is expected, check CSV tags and template conditions."));
    }

    private static void AddDuplicateMailIssues(List<PreflightIssue> issues, IReadOnlyList<GeneratedMail> mails)
    {
        var duplicateGroups = mails
            .GroupBy(mail => CreateDuplicateMailKey(mail.ToAddress, mail.Subject, mail.Body), DuplicateMailKeyComparer.Instance)
            .Where(group => group.Count() > 1)
            .ToList();

        foreach (var group in duplicateGroups)
        {
            var rows = group
                .Select(mail => mail.RowNumber)
                .OrderBy(row => row)
                .ToArray();
            var target = group.First().ToAddress;
            var details = $"Possible duplicate mail content. Rows: {string.Join(", ", rows)}";

            issues.Add(new PreflightIssue(
                "Warning",
                "Duplicate Mail",
                JoinRows(rows),
                target,
                details,
                "To / Subject / Body",
                "Review whether these rows are intentionally identical. If not, edit the CSV row or template content before sending."));
        }
    }

    private static void AddDuplicateEmailAcrossCsvIssues(List<PreflightIssue> issues, IReadOnlyList<GeneratedMail> mails)
    {
        var duplicateGroups = mails
            .Where(mail => EmailValidator.IsValid(mail.ToAddress))
            .Where(mail => !string.IsNullOrWhiteSpace(mail.SourceFilePath))
            .GroupBy(mail => mail.ToAddress.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group
                .Select(mail => mail.SourceFilePath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() > 1)
            .ToList();

        foreach (var group in duplicateGroups)
        {
            var rows = group
                .Select(mail => mail.RowNumber)
                .OrderBy(row => row)
                .ToArray();
            var files = group
                .Select(mail => Path.GetFileName(mail.SourceFilePath))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(fileName => fileName, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();

            issues.Add(new PreflightIssue(
                "Warning",
                "Duplicate Email Across CSV",
                JoinRows(rows),
                group.Key,
                $"Same recipient appears in multiple CSV files: {string.Join(", ", files)}.",
                "Email Column",
                "Confirm whether the same recipient should receive multiple mails. If not, uncheck one CSV file or remove the duplicate row."));
        }
    }

    private static void AddPreviouslySentDuplicateIssues(
        List<PreflightIssue> issues,
        IReadOnlyList<GeneratedMail> mails,
        IReadOnlyList<SendHistoryItem> sendHistory)
    {
        var successfulHistory = sendHistory
            .Where(item => item.Status == MailSendStatus.Success)
            .Where(item => !string.IsNullOrWhiteSpace(item.ToAddress))
            .Where(item => !string.IsNullOrWhiteSpace(item.Subject))
            .Where(item => !string.IsNullOrWhiteSpace(item.Body))
            .ToList();

        if (successfulHistory.Count == 0)
        {
            return;
        }

        var historyLookup = successfulHistory
            .GroupBy(item => CreateDuplicateMailKey(item.ToAddress, item.Subject, item.Body), DuplicateMailKeyComparer.Instance)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.Timestamp).ToList(), DuplicateMailKeyComparer.Instance);

        foreach (var mail in mails)
        {
            var key = CreateDuplicateMailKey(mail.ToAddress, mail.Subject, mail.Body);
            if (!historyLookup.TryGetValue(key, out var matches))
            {
                continue;
            }

            var latest = matches[0];
            var timestampText = latest.Timestamp == DateTime.MinValue
                ? "an earlier send"
                : latest.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");

            issues.Add(new PreflightIssue(
                "Warning",
                "Previously Sent Duplicate",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                $"Same To/Subject/Body was already sent {matches.Count} time(s). Latest success: {timestampText}.",
                "To / Subject / Body",
                "Confirm this is an intentional resend. If not, remove this row or change the template/content."));
        }
    }

    private static void AddSameDomainIssues(List<PreflightIssue> issues, IReadOnlyList<GeneratedMail> mails)
    {
        var domainGroups = mails
            .Where(mail => EmailValidator.IsValid(mail.ToAddress))
            .Select(mail => new { Mail = mail, Domain = GetDomain(mail.ToAddress) })
            .Where(item => !string.IsNullOrWhiteSpace(item.Domain))
            .GroupBy(item => item.Domain!, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() >= SameDomainWarningMinimumCount)
            .OrderByDescending(group => group.Count())
            .ToList();

        foreach (var group in domainGroups)
        {
            var rows = group.Select(item => item.Mail.RowNumber).OrderBy(row => row).ToArray();
            issues.Add(new PreflightIssue(
                "Info",
                "Same Domain Concentration",
                JoinRows(rows),
                group.Key,
                $"{group.Count()} mails target the same domain.",
                "Email Column",
                "Consider using a longer interval, Max / Min limit, or Same Domain Wait to reduce delivery risk."));
        }
    }

    private static string JoinRows(IEnumerable<int> rows)
    {
        return $"Rows {string.Join(", ", rows)}";
    }

    private static string GetDomain(string address)
    {
        var atIndex = address.LastIndexOf('@');
        return atIndex >= 0 && atIndex < address.Length - 1
            ? address[(atIndex + 1)..].Trim()
            : string.Empty;
    }

    private static DuplicateMailKey CreateDuplicateMailKey(string toAddress, string subject, string body)
    {
        return new DuplicateMailKey(
            toAddress.Trim(),
            subject.Trim(),
            HashBody(body));
    }

    private static string NormalizeBody(string body)
    {
        return body.Replace("\r\n", "\n").Trim();
    }

    private static string HashBody(string body)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(NormalizeBody(body)));
        return Convert.ToHexString(bytes);
    }

    private sealed record DuplicateMailKey(string ToAddress, string Subject, string BodyHash);

    private sealed class DuplicateMailKeyComparer : IEqualityComparer<DuplicateMailKey>
    {
        public static DuplicateMailKeyComparer Instance { get; } = new();

        public bool Equals(DuplicateMailKey? x, DuplicateMailKey? y)
        {
            if (x is null || y is null)
            {
                return x is null && y is null;
            }

            return string.Equals(x.ToAddress, y.ToAddress, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(x.Subject, y.Subject, StringComparison.Ordinal) &&
                   string.Equals(x.BodyHash, y.BodyHash, StringComparison.Ordinal);
        }

        public int GetHashCode(DuplicateMailKey obj)
        {
            return HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ToAddress),
                obj.Subject.GetHashCode(StringComparison.Ordinal),
                obj.BodyHash.GetHashCode(StringComparison.Ordinal));
        }
    }
}
