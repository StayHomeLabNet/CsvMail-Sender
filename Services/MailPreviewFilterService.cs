using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class MailPreviewFilterService
{
    public List<MailPreviewFilterField> BuildFields(IEnumerable<GeneratedMail> mails)
    {
        var filterFields = new List<MailPreviewFilterField>
        {
            new(MailPreviewFilterKeys.RowNumber, "Row"),
            new(MailPreviewFilterKeys.ToAddress, "To"),
            new(MailPreviewFilterKeys.Subject, "Subject"),
            new(MailPreviewFilterKeys.Body, "Body"),
            new(MailPreviewFilterKeys.Status, "Status")
        };

        foreach (var header in mails
                     .SelectMany(mail => mail.SourceValues.Keys)
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(header => header, StringComparer.CurrentCultureIgnoreCase))
        {
            filterFields.Add(new($"{MailPreviewFilterKeys.CsvPrefix}{header}", $"CSV: {header}"));
        }

        return filterFields;
    }

    public bool Matches(GeneratedMail mail, MailPreviewFilterField? field, string mode, string filterValue)
    {
        if (field is null)
        {
            return true;
        }

        if (field.Key == MailPreviewFilterKeys.Status)
        {
            var localizedStatus = mail.IsValid
                ? LocalizationService.T("OK")
                : string.Join(" / ", mail.ValidationErrors.Select(LocalizationService.UserMessage));
            var rawStatus = mail.IsValid
                ? "OK"
                : string.Join(" / ", mail.ValidationErrors);

            return MatchesValue(localizedStatus, mode, filterValue) ||
                   (!string.Equals(localizedStatus, rawStatus, StringComparison.Ordinal) &&
                    MatchesValue(rawStatus, mode, filterValue));
        }

        var value = GetFieldValue(mail, field.Key);
        return MatchesValue(value, mode, filterValue);
    }

    private static bool MatchesValue(string value, string mode, string filterValue)
    {
        return mode switch
        {
            "Equals" => string.Equals(value, filterValue, StringComparison.OrdinalIgnoreCase),
            "Starts With" => value.StartsWith(filterValue, StringComparison.OrdinalIgnoreCase),
            "Ends With" => value.EndsWith(filterValue, StringComparison.OrdinalIgnoreCase),
            "Is Empty" => string.IsNullOrWhiteSpace(value),
            "Is Not Empty" => !string.IsNullOrWhiteSpace(value),
            _ => value.Contains(filterValue, StringComparison.OrdinalIgnoreCase)
        };
    }

    private static string GetFieldValue(GeneratedMail mail, string key)
    {
        return key switch
        {
            MailPreviewFilterKeys.RowNumber => mail.RowNumber.ToString(),
            MailPreviewFilterKeys.ToAddress => mail.ToAddress,
            MailPreviewFilterKeys.Subject => mail.Subject,
            MailPreviewFilterKeys.Status => mail.IsValid
                ? LocalizationService.T("OK")
                : string.Join(" / ", mail.ValidationErrors.Select(LocalizationService.UserMessage)),
            MailPreviewFilterKeys.Body => mail.Body,
            _ when key.StartsWith(MailPreviewFilterKeys.CsvPrefix, StringComparison.Ordinal) =>
                mail.SourceValues.TryGetValue(key[MailPreviewFilterKeys.CsvPrefix.Length..], out var value) ? value : string.Empty,
            _ => string.Empty
        };
    }
}

public sealed record MailPreviewFilterField(string Key, string Label)
{
    public override string ToString() => Label;
}

public static class MailPreviewFilterKeys
{
    public const string RowNumber = "RowNumber";
    public const string ToAddress = "ToAddress";
    public const string Subject = "Subject";
    public const string Status = "Status";
    public const string Body = "Body";
    public const string CsvPrefix = "CSV:";
}
