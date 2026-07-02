using System.Net;
using System.Text.RegularExpressions;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class MailPreviewHtmlRenderer
{
    private static readonly Regex DangerousElementRegex = new(
        @"<\s*(script|iframe|object|embed|applet|base|meta|link|svg|math)\b[^>]*>.*?<\s*/\s*\1\s*>|<\s*(script|iframe|object|embed|applet|base|meta|link|svg|math)\b[^>]*?/?>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex EventHandlerAttributeRegex = new(
        @"\s+on[a-zA-Z]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex DangerousUrlAttributeRegex = new(
        @"\s+(href|src|srcset|xlink:href|formaction|poster|srcdoc)\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex StyleAttributeRegex = new(
        @"\s+style\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    public string Render(GeneratedMail mail)
    {
        if (mail.BodyFormat == MailBodyFormat.Html)
        {
            return SanitizeHtml(mail.Body);
        }

        var encodedBody = WebUtility.HtmlEncode(mail.Body).Replace("\r\n", "\n").Replace("\n", "<br>");
        return $$"""
<!doctype html>
<html>
<head>
  <meta charset="utf-8">
  <style>
    body {
      font-family: "Segoe UI", sans-serif;
      font-size: 14px;
      line-height: 1.6;
      margin: 16px;
      color: #222;
      white-space: normal;
      word-break: break-word;
    }
  </style>
</head>
<body>{{encodedBody}}</body>
</html>
""";
    }

    private static string SanitizeHtml(string html)
    {
        var sanitized = DangerousElementRegex.Replace(html, string.Empty);
        sanitized = EventHandlerAttributeRegex.Replace(sanitized, string.Empty);
        sanitized = DangerousUrlAttributeRegex.Replace(sanitized, match =>
        {
            var attributeName = match.Groups[1].Value;
            var rawValue = match.Groups[2].Value.Trim();
            var unquotedValue = rawValue.Trim('"', '\'').Trim();

            if (attributeName.Equals("srcset", StringComparison.OrdinalIgnoreCase) ||
                attributeName.Equals("srcdoc", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return IsDangerousUrl(unquotedValue) ? $" {attributeName}=\"#\"" : match.Value;
        });

        return StyleAttributeRegex.Replace(sanitized, match =>
        {
            var rawValue = match.Groups[1].Value;
            var styleValue = rawValue.Trim('"', '\'');
            return IsDangerousStyle(styleValue) ? string.Empty : match.Value;
        });
    }

    private static bool IsDangerousUrl(string value)
    {
        var normalized = NormalizeDangerousText(value).TrimStart();
        return normalized.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("vbscript:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("http:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("ftp:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("file:", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith("//", StringComparison.Ordinal);
    }

    private static bool IsDangerousStyle(string value)
    {
        var normalized = NormalizeDangerousText(value);
        return normalized.Contains("expression(", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("javascript:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("vbscript:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("behavior:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("url(", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeDangerousText(string value)
    {
        var htmlDecoded = WebUtility.HtmlDecode(value);
        var urlDecoded = WebUtility.UrlDecode(htmlDecoded);
        return RemoveAsciiWhitespace(urlDecoded);
    }

    private static string RemoveAsciiWhitespace(string value)
    {
        return string.Concat(value.Where(ch => ch is not (' ' or '\t' or '\r' or '\n' or '\f')));
    }
}
