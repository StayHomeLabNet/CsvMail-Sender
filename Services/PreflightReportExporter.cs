using System.Text;
using System.Text.RegularExpressions;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed class PreflightReportExporter
{
    private static readonly Regex RowNumberRegex = new(@"\b\d+\b", RegexOptions.Compiled);

    public void ExportCsv(string filePath, IReadOnlyList<GeneratedMail> mails, PreflightCheckResult result)
    {
        var reportRows = BuildRows(mails, result);
        var lines = new List<string>
        {
            "\"Row\",\"To\",\"CC\",\"BCC\",\"Subject\",\"Body Format\",\"Attachments\",\"Validation Status\",\"Validation Errors\",\"Related Issues\",\"Fix Guidance\""
        };

        lines.AddRange(reportRows.Select(row => string.Join(",",
            EscapeCsv(row.RowNumber.ToString()),
            EscapeCsv(row.ToAddress),
            EscapeCsv(row.CcAddresses),
            EscapeCsv(row.BccAddresses),
            EscapeCsv(row.Subject),
            EscapeCsv(row.BodyFormat),
            EscapeCsv(row.Attachments),
            EscapeCsv(row.ValidationStatus),
            EscapeCsv(row.ValidationErrors),
            EscapeCsv(row.RelatedIssues),
            EscapeCsv(row.FixGuidance))));

        File.WriteAllLines(filePath, lines, Encoding.UTF8);
    }

    public void ExportHtml(string filePath, IReadOnlyList<GeneratedMail> mails, PreflightCheckResult result)
    {
        var reportRows = BuildRows(mails, result);
        var issueSummary = result.Issues
            .GroupBy(issue => issue.Category)
            .OrderByDescending(group => group.Count())
            .Select(group => $"<li><strong>{HtmlEncode(group.Key)}</strong>: {group.Count()}</li>");

        var rowHtml = string.Join(Environment.NewLine, reportRows.Select(row => $$"""
<tr class="{{row.RowCssClass}}">
  <td>{{row.RowNumber}}</td>
  <td>{{HtmlEncode(row.ToAddress)}}</td>
  <td>{{HtmlEncode(row.CcAddresses)}}</td>
  <td>{{HtmlEncode(row.BccAddresses)}}</td>
  <td>{{HtmlEncode(row.Subject)}}</td>
  <td>{{HtmlEncode(row.BodyFormat)}}</td>
  <td>{{HtmlEncode(row.Attachments)}}</td>
  <td>{{HtmlEncode(row.ValidationStatus)}}</td>
  <td>{{HtmlEncode(row.ValidationErrors)}}</td>
  <td>{{HtmlEncode(row.RelatedIssues)}}</td>
  <td>{{HtmlEncode(row.FixGuidance)}}</td>
</tr>
"""));

        var html = $$"""
<!doctype html>
<html>
<head>
  <meta charset="utf-8">
  <title>CsvMail Sender Dry Run Report</title>
  <style>
    body {
      font-family: "Segoe UI", sans-serif;
      margin: 24px;
      color: #222;
      background: #faf9f5;
    }
    h1 {
      margin-bottom: 8px;
    }
    .summary {
      margin-bottom: 18px;
      padding: 16px 18px;
      background: #fff;
      border: 1px solid #d8d3c6;
      border-radius: 10px;
    }
    .summary ul {
      margin: 8px 0 0 18px;
    }
    table {
      width: 100%;
      border-collapse: collapse;
      background: #fff;
      table-layout: fixed;
    }
    th, td {
      border: 1px solid #ddd7cb;
      padding: 8px 10px;
      text-align: left;
      vertical-align: top;
      word-break: break-word;
    }
    th {
      background: #f0ece2;
    }
    tr.error-row td {
      background: #fff1f1;
    }
    tr.warning-row td {
      background: #fff9df;
    }
    tr.ok-row td {
      background: #f7fff5;
    }
  </style>
</head>
<body>
  <h1>CsvMail Sender Dry Run Report</h1>
  <div class="summary">
    <div>Created: {{DateTime.Now:yyyy-MM-dd HH:mm:ss}}</div>
    <div>Total mails: {{mails.Count}}</div>
    <div>Total issues: {{result.Issues.Count}}</div>
    <ul>
      {{string.Join(Environment.NewLine, issueSummary)}}
    </ul>
  </div>
  <table>
    <thead>
      <tr>
        <th style="width: 50px;">Row</th>
        <th style="width: 150px;">To</th>
        <th style="width: 120px;">CC</th>
        <th style="width: 120px;">BCC</th>
        <th style="width: 180px;">Subject</th>
        <th style="width: 90px;">Body Format</th>
        <th style="width: 140px;">Attachments</th>
        <th style="width: 110px;">Validation</th>
        <th style="width: 220px;">Validation Errors</th>
        <th style="width: 260px;">Related Issues</th>
        <th>Fix Guidance</th>
      </tr>
    </thead>
    <tbody>
      {{rowHtml}}
    </tbody>
  </table>
</body>
</html>
""";

        File.WriteAllText(filePath, html, Encoding.UTF8);
    }

    private static List<PreflightReportRow> BuildRows(IReadOnlyList<GeneratedMail> mails, PreflightCheckResult result)
    {
        var issueMap = BuildIssueMap(result.Issues);
        return mails
            .OrderBy(mail => mail.RowNumber)
            .Select(mail =>
            {
                issueMap.TryGetValue(mail.RowNumber, out var relatedIssues);
                var issueText = relatedIssues is { Count: > 0 }
                    ? string.Join(" | ", relatedIssues.Select(issue => $"{issue.Category}: {issue.Details}"))
                    : "None";
                var fixGuidance = relatedIssues is { Count: > 0 }
                    ? string.Join(" | ", relatedIssues.Select(issue =>
                        string.IsNullOrWhiteSpace(issue.CauseColumn)
                            ? issue.FixSuggestion
                            : $"{issue.CauseColumn}: {issue.FixSuggestion}"))
                    : "None";
                var validationErrors = mail.ValidationErrors.Count > 0
                    ? string.Join(" | ", mail.ValidationErrors)
                    : "None";
                var hasErrorIssue = relatedIssues?.Any(issue => string.Equals(issue.Severity, "Error", StringComparison.OrdinalIgnoreCase)) == true;
                var hasWarningIssue = relatedIssues?.Any(issue => string.Equals(issue.Severity, "Warning", StringComparison.OrdinalIgnoreCase)) == true;
                var cssClass = !mail.IsValid || hasErrorIssue
                    ? "error-row"
                    : hasWarningIssue
                        ? "warning-row"
                        : "ok-row";

                return new PreflightReportRow(
                    mail.RowNumber,
                    mail.ToAddress,
                    JoinOrNone(mail.CcAddresses),
                    JoinOrNone(mail.BccAddresses),
                    mail.Subject,
                    mail.BodyFormat.ToString(),
                    JoinOrNone(mail.AttachmentPaths.Select(path => Path.GetFileName(path) ?? string.Empty)),
                    mail.IsValid ? "OK" : "Invalid",
                    validationErrors,
                    issueText,
                    fixGuidance,
                    cssClass);
            })
            .ToList();
    }

    private static Dictionary<int, List<PreflightIssue>> BuildIssueMap(IReadOnlyList<PreflightIssue> issues)
    {
        var map = new Dictionary<int, List<PreflightIssue>>();
        foreach (var issue in issues)
        {
            foreach (var rowNumber in ExtractRowNumbers(issue.RowLabel))
            {
                if (!map.TryGetValue(rowNumber, out var list))
                {
                    list = [];
                    map[rowNumber] = list;
                }

                list.Add(issue);
            }
        }

        return map;
    }

    private static IEnumerable<int> ExtractRowNumbers(string rowLabel)
    {
        return RowNumberRegex.Matches(rowLabel)
            .Select(match => int.TryParse(match.Value, out var rowNumber) ? rowNumber : 0)
            .Where(rowNumber => rowNumber > 0)
            .Distinct();
    }

    private static string JoinOrNone(IEnumerable<string> values)
    {
        var items = values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToArray();
        return items.Length == 0 ? "None" : string.Join(", ", items);
    }

    private static string EscapeCsv(string? value)
    {
        return CsvExportUtil.EscapeCell(value);
    }

    private static string HtmlEncode(string? value)
    {
        return System.Net.WebUtility.HtmlEncode(value ?? string.Empty);
    }

    private sealed record PreflightReportRow(
        int RowNumber,
        string ToAddress,
        string CcAddresses,
        string BccAddresses,
        string Subject,
        string BodyFormat,
        string Attachments,
        string ValidationStatus,
        string ValidationErrors,
        string RelatedIssues,
        string FixGuidance,
        string RowCssClass);
}
