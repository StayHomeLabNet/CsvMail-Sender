using MimeKit;

namespace CsvMailSender.Utils;

public static class EmailValidator
{
    private static readonly ParserOptions StrictOptions = new()
    {
        AllowAddressesWithoutDomain = false
    };

    public static bool IsValid(string? email)
    {
        return TryParseMailbox(email, out _);
    }

    public static bool TryParseMailbox(string? email, out MailboxAddress mailbox)
    {
        mailbox = null!;
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var trimmed = email.Trim();
        if (trimmed.Contains('\r') || trimmed.Contains('\n'))
        {
            return false;
        }

        if (!MailboxAddress.TryParse(StrictOptions, trimmed, out var parsed) || parsed is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(parsed.Address))
        {
            return false;
        }

        var atIndex = parsed.Address.LastIndexOf('@');
        if (atIndex <= 0 || atIndex >= parsed.Address.Length - 1)
        {
            return false;
        }

        var domain = parsed.Address[(atIndex + 1)..];
        if (string.IsNullOrWhiteSpace(domain) || domain.Any(char.IsWhiteSpace))
        {
            return false;
        }

        mailbox = parsed;
        return true;
    }

    public static IEnumerable<string> SplitAddresses(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            yield break;
        }

        var start = 0;
        var inQuotes = false;
        for (var i = 0; i < rawValue.Length; i++)
        {
            var ch = rawValue[i];
            if (ch == '"')
            {
                if (inQuotes && i > 0 && rawValue[i - 1] == '\\')
                {
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && ch is ',' or ';' or '\r' or '\n')
            {
                var segment = rawValue[start..i].Trim();
                if (!string.IsNullOrWhiteSpace(segment))
                {
                    yield return segment;
                }

                start = i + 1;
            }
        }

        if (start < rawValue.Length)
        {
            var tail = rawValue[start..].Trim();
            if (!string.IsNullOrWhiteSpace(tail))
            {
                yield return tail;
            }
        }
    }
}
