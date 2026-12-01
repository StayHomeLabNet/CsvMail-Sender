using System.Text.RegularExpressions;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed partial class PreflightCheckService
{
    private const int LargeBccWarningMinimumCount = 10;
    private static readonly Regex UnresolvedTagRegex = new(@"\[\[[^\[\]]+\]\]", RegexOptions.Compiled);

    private static void AddRowLevelIssues(List<PreflightIssue> issues, GeneratedMail mail)
    {
        if (string.IsNullOrWhiteSpace(mail.ToAddress))
        {
            issues.Add(new PreflightIssue(
                "Error",
                "Empty To",
                $"Row {mail.RowNumber}",
                string.Empty,
                "The To address is empty.",
                "Email Column",
                "Fill the recipient email address in the CSV before sending."));
        }
        else if (!EmailValidator.IsValid(mail.ToAddress))
        {
            issues.Add(new PreflightIssue(
                "Error",
                "Invalid Email",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                "The To address is invalid.",
                FindSourceColumns(mail, mail.ToAddress, "Email Column"),
                "Fix the recipient email address in the CSV. Example: user@example.com"));
        }

        if (string.IsNullOrWhiteSpace(mail.Subject))
        {
            issues.Add(new PreflightIssue(
                "Warning",
                "Empty Subject",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                "The subject is empty.",
                "Subject",
                "Enter a subject in the template, or make sure any subject tags have values in the CSV."));
        }

        if (string.IsNullOrWhiteSpace(mail.Body))
        {
            issues.Add(new PreflightIssue(
                "Warning",
                "Empty Body",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                "The body is empty.",
                "Body",
                "Enter body text in the template, or make sure body tags resolve to non-empty CSV values."));
        }

        if (mail.AttachmentPaths.Count == 0)
        {
            issues.Add(new PreflightIssue(
                "Info",
                "No Attachments",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                "This mail will be sent without attachments.",
                "Attachment settings",
                "No action is needed if attachments are optional. Otherwise add common attachments or an attachment column."));
        }

        var unresolvedTags = FindUnresolvedTags(mail.Subject)
            .Concat(FindUnresolvedTags(mail.Body))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (unresolvedTags.Length > 0)
        {
            issues.Add(new PreflightIssue(
                "Warning",
                "Unresolved Tags",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                $"Unresolved template tag(s) remain: {string.Join(", ", unresolvedTags)}.",
                "Subject / Body",
                "Check the template syntax and CSV column names before sending."));
        }

        if (mail.BccAddresses.Count >= LargeBccWarningMinimumCount)
        {
            issues.Add(new PreflightIssue(
                "Warning",
                "Large BCC",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                $"{mail.BccAddresses.Count} BCC recipient(s) will be added to this mail.",
                "BCC / BCC Column",
                "Confirm this is intentional. For large recipient lists, prefer one generated mail per recipient."));
        }

        foreach (var error in mail.ValidationErrors)
        {
            AddValidationErrorIssue(issues, mail, error);
        }
    }

    private static void AddValidationErrorIssue(List<PreflightIssue> issues, GeneratedMail mail, string error)
    {
        if (error.StartsWith("Required tag values are empty:", StringComparison.OrdinalIgnoreCase))
        {
            var tags = ExtractMessageSuffix(error, "Required tag values are empty:");
            issues.Add(new PreflightIssue(
                "Warning",
                "Empty Required Tags",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                tags,
                $"Fill the CSV value(s) for: {tags}. If they are optional, remove the tag from the required part of the template."));
        }
        else if (error.StartsWith("Unknown CSV tags:", StringComparison.OrdinalIgnoreCase))
        {
            var tags = ExtractMessageSuffix(error, "Unknown CSV tags:");
            issues.Add(new PreflightIssue(
                "Error",
                "Unknown Tags",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                tags,
                $"Make the template tag name match a CSV header, or add the missing CSV column(s): {tags}."));
        }
        else if (error.StartsWith("Template syntax error:", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new PreflightIssue(
                "Error",
                "Template Syntax Error",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                "Subject / Body / CC / BCC",
                "Check [[if:...]], [[else]], [[endif]], and [[tag]] brackets in the template."));
        }
        else if (error.StartsWith("Blocked unsafe attachment path(s):", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new PreflightIssue(
                "Error",
                "Unsafe Attachment Path",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                "Attachment Column",
                "Place row attachments inside the CSV folder using a relative path, without '..' or UNC paths."));
        }
        else if (error.StartsWith("Attachment files not found:", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new PreflightIssue(
                "Error",
                "Missing Attachments",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                "Attachment Column / Common Attachments",
                "Check that each attachment path exists and is accessible from this PC."));
        }
        else if (error.StartsWith("Invalid CC address", StringComparison.OrdinalIgnoreCase))
        {
            var value = ExtractMessageSuffix(error, "Invalid CC address(es):");
            issues.Add(new PreflightIssue(
                "Error",
                "Invalid CC",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                FindSourceColumns(mail, value, "CC / CC Column"),
                "Fix the CC address format. Separate multiple addresses with comma, semicolon, or new lines."));
        }
        else if (error.StartsWith("Invalid BCC address", StringComparison.OrdinalIgnoreCase))
        {
            var value = ExtractMessageSuffix(error, "Invalid BCC address(es):");
            issues.Add(new PreflightIssue(
                "Error",
                "Invalid BCC",
                $"Row {mail.RowNumber}",
                mail.ToAddress,
                error,
                FindSourceColumns(mail, value, "BCC / BCC Column"),
                "Fix the BCC address format. Separate multiple addresses with comma, semicolon, or new lines."));
        }
    }

    private static string FindSourceColumns(GeneratedMail mail, string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var matches = mail.SourceValues
            .Where(pair => string.Equals(pair.Value.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(pair => pair.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return matches.Length == 0 ? fallback : string.Join(", ", matches);
    }

    private static string ExtractMessageSuffix(string message, string prefix)
    {
        return message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? message[prefix.Length..].Trim().TrimEnd('.')
            : string.Empty;
    }

    private static IEnumerable<string> FindUnresolvedTags(string text)
    {
        return UnresolvedTagRegex.Matches(text)
            .Select(match => match.Value)
            .Where(value => !value.Equals("[[else]]", StringComparison.OrdinalIgnoreCase) &&
                            !value.Equals("[[endif]]", StringComparison.OrdinalIgnoreCase));
    }
}
