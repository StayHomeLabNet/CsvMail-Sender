using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

internal sealed class TemplateRecipientResolver
{
    public string ResolveToAddress(CsvRowData row, string emailColumnName)
    {
        return row.Values.TryGetValue(emailColumnName, out var email) ? email.Trim() : string.Empty;
    }

    public List<string> ResolveCcAddresses(string fixedAddresses, MailTemplate template, CsvRowData row)
    {
        return ResolveRecipientAddresses(fixedAddresses, template.CcColumnName, row);
    }

    public List<string> ResolveBccAddresses(string fixedAddresses, MailTemplate template, CsvRowData row)
    {
        return ResolveRecipientAddresses(fixedAddresses, template.BccColumnName, row);
    }

    private static List<string> ResolveRecipientAddresses(string fixedAddresses, string columnName, CsvRowData row)
    {
        var addresses = new List<string>();
        addresses.AddRange(EmailValidator.SplitAddresses(fixedAddresses));

        if (!string.IsNullOrWhiteSpace(columnName) &&
            row.Values.TryGetValue(columnName, out var rawValue) &&
            !string.IsNullOrWhiteSpace(rawValue))
        {
            addresses.AddRange(EmailValidator.SplitAddresses(rawValue));
        }

        return addresses
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
