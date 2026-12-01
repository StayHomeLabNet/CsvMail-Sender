using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class MailPreviewHtmlRenderer
{
    private static readonly HashSet<string> AllowedElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "html", "head", "body", "div", "span", "p", "br", "hr",
        "h1", "h2", "h3", "h4", "h5", "h6",
        "ul", "ol", "li", "dl", "dt", "dd",
        "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption", "colgroup", "col",
        "strong", "b", "em", "i", "u", "s", "del", "ins", "sub", "sup", "small", "mark",
        "blockquote", "pre", "code", "a", "img", "center", "font",
        "section", "article", "header", "footer", "main", "aside", "nav",
        "figure", "figcaption", "details", "summary", "abbr", "cite", "q", "time", "address"
    };

    private static readonly HashSet<string> VoidElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "br", "hr", "img", "col"
    };

    private static readonly HashSet<string> DropContentElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "style", "iframe", "frame", "frameset", "noframes", "noembed", "noscript",
        "object", "embed", "applet", "svg", "math", "template", "textarea", "title", "xml", "xmp", "plaintext"
    };

    private static readonly HashSet<string> AllowedGlobalAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "align", "valign", "width", "height", "colspan", "rowspan",
        "cellpadding", "cellspacing", "border", "bgcolor", "color", "face", "size",
        "dir", "lang", "title", "alt", "role", "style"
    };

    private static readonly HashSet<string> AllowedCssProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "color", "background-color", "font-family", "font-size", "font-weight", "font-style",
        "text-align", "text-decoration", "line-height",
        "margin", "margin-top", "margin-right", "margin-bottom", "margin-left",
        "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
        "border", "border-top", "border-right", "border-bottom", "border-left",
        "border-color", "border-style", "border-width", "border-radius", "border-collapse",
        "width", "height", "max-width", "min-width", "max-height", "min-height",
        "display", "vertical-align", "word-break", "overflow-wrap", "white-space", "table-layout", "list-style-type"
    };

    private static readonly Regex CssCommentRegex = new(@"/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex CssEscapeRegex = new(@"\\[0-9a-fA-F]{1,6}\s?|\\.", RegexOptions.Compiled);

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
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        var output = new StringBuilder(html.Length);
        var droppedScopeStack = new Stack<string>();
        var index = 0;

        while (index < html.Length)
        {
            var ltIndex = html.IndexOf('<', index);
            if (ltIndex < 0)
            {
                if (droppedScopeStack.Count == 0)
                {
                    AppendSafeText(output, html.AsSpan(index));
                }

                break;
            }

            if (ltIndex > index && droppedScopeStack.Count == 0)
            {
                AppendSafeText(output, html.AsSpan(index, ltIndex - index));
            }

            if (ltIndex + 3 < html.Length && html.AsSpan(ltIndex, 4).SequenceEqual("<!--"))
            {
                var commentEnd = html.IndexOf("-->", ltIndex + 4, StringComparison.Ordinal);
                index = commentEnd >= 0 ? commentEnd + 3 : html.Length;
                continue;
            }

            if (ltIndex + 1 < html.Length && html[ltIndex + 1] == '!')
            {
                var declEnd = html.IndexOf('>', ltIndex + 2);
                if (declEnd < 0)
                {
                    break;
                }

                var declContent = html.AsSpan(ltIndex + 2, declEnd - (ltIndex + 2)).Trim();
                if (droppedScopeStack.Count == 0 &&
                    declContent.StartsWith("doctype", StringComparison.OrdinalIgnoreCase))
                {
                    output.Append("<!doctype html>");
                }

                index = declEnd + 1;
                continue;
            }

            if (ltIndex + 1 < html.Length && html[ltIndex + 1] == '?')
            {
                var piEnd = html.IndexOf('>', ltIndex + 2);
                index = piEnd >= 0 ? piEnd + 1 : html.Length;
                continue;
            }

            if (!TryParseTag(html, ltIndex, out var tag, out var nextIndex))
            {
                if (droppedScopeStack.Count == 0)
                {
                    output.Append("&lt;");
                }

                index = ltIndex + 1;
                continue;
            }

            index = nextIndex;

            if (droppedScopeStack.Count > 0)
            {
                if (tag.IsClosing && string.Equals(tag.Name, droppedScopeStack.Peek(), StringComparison.OrdinalIgnoreCase))
                {
                    droppedScopeStack.Pop();
                }
                else if (!tag.IsClosing && !tag.IsSelfClosing &&
                         string.Equals(tag.Name, droppedScopeStack.Peek(), StringComparison.OrdinalIgnoreCase))
                {
                    droppedScopeStack.Push(tag.Name);
                }

                continue;
            }

            if (DropContentElements.Contains(tag.Name))
            {
                if (!tag.IsClosing && !tag.IsSelfClosing)
                {
                    droppedScopeStack.Push(tag.Name);
                }

                continue;
            }

            if (!AllowedElements.Contains(tag.Name))
            {
                continue;
            }

            if (tag.IsClosing)
            {
                if (!VoidElements.Contains(tag.Name))
                {
                    output.Append("</").Append(tag.Name.ToLowerInvariant()).Append('>');
                }

                continue;
            }

            output.Append('<').Append(tag.Name.ToLowerInvariant());
            foreach (var (attrName, attrValue) in tag.Attributes)
            {
                var sanitizedAttr = SanitizeAttribute(tag.Name, attrName, attrValue);
                if (sanitizedAttr is not null)
                {
                    output.Append(' ')
                        .Append(sanitizedAttr.Value.Name)
                        .Append("=\"")
                        .Append(WebUtility.HtmlEncode(sanitizedAttr.Value.Value))
                        .Append('"');
                }
            }

            output.Append('>');
        }

        return output.ToString();
    }

    private static void AppendSafeText(StringBuilder output, ReadOnlySpan<char> text)
    {
        foreach (var ch in text)
        {
            if (ch == '<')
            {
                output.Append("&lt;");
            }
            else if (ch == '>')
            {
                output.Append("&gt;");
            }
            else
            {
                output.Append(ch);
            }
        }
    }

    private static bool TryParseTag(string html, int ltIndex, out ParsedTag tag, out int nextIndex)
    {
        tag = default;
        nextIndex = ltIndex + 1;

        var cursor = ltIndex + 1;
        while (cursor < html.Length && char.IsWhiteSpace(html[cursor]))
        {
            cursor++;
        }

        var isClosing = false;
        if (cursor < html.Length && html[cursor] == '/')
        {
            isClosing = true;
            cursor++;
            while (cursor < html.Length && char.IsWhiteSpace(html[cursor]))
            {
                cursor++;
            }
        }

        var nameStart = cursor;
        while (cursor < html.Length && IsTagNameChar(html[cursor]))
        {
            cursor++;
        }

        if (cursor == nameStart)
        {
            return false;
        }

        var tagName = html[nameStart..cursor];
        var attributes = new List<(string Name, string Value)>();
        var isSelfClosing = false;

        while (cursor < html.Length)
        {
            while (cursor < html.Length && char.IsWhiteSpace(html[cursor]))
            {
                cursor++;
            }

            if (cursor >= html.Length)
            {
                nextIndex = html.Length;
                tag = new ParsedTag(tagName, isClosing, true, attributes);
                return true;
            }

            if (html[cursor] == '>')
            {
                nextIndex = cursor + 1;
                tag = new ParsedTag(tagName, isClosing, isSelfClosing, attributes);
                return true;
            }

            if (html[cursor] == '/')
            {
                isSelfClosing = true;
                cursor++;
                continue;
            }

            var attrStart = cursor;
            while (cursor < html.Length &&
                   !char.IsWhiteSpace(html[cursor]) &&
                   html[cursor] is not ('=' or '>' or '/' or '"' or '\''))
            {
                cursor++;
            }

            if (cursor == attrStart)
            {
                cursor++;
                continue;
            }

            var attrName = html[attrStart..cursor];
            while (cursor < html.Length && char.IsWhiteSpace(html[cursor]))
            {
                cursor++;
            }

            var attrValue = string.Empty;
            if (cursor < html.Length && html[cursor] == '=')
            {
                cursor++;
                while (cursor < html.Length && char.IsWhiteSpace(html[cursor]))
                {
                    cursor++;
                }

                if (cursor < html.Length && html[cursor] is '"' or '\'')
                {
                    var quote = html[cursor];
                    cursor++;
                    var valStart = cursor;
                    var closeQuote = html.IndexOf(quote, cursor);
                    if (closeQuote < 0)
                    {
                        attrValue = html[valStart..];
                        nextIndex = html.Length;
                        attributes.Add((attrName, attrValue));
                        tag = new ParsedTag(tagName, isClosing, true, attributes);
                        return true;
                    }

                    attrValue = html[valStart..closeQuote];
                    cursor = closeQuote + 1;
                }
                else
                {
                    var valStart = cursor;
                    while (cursor < html.Length && !char.IsWhiteSpace(html[cursor]) && html[cursor] != '>')
                    {
                        cursor++;
                    }

                    attrValue = html[valStart..cursor];
                }
            }

            if (!isClosing)
            {
                attributes.Add((attrName, attrValue));
            }
        }

        nextIndex = html.Length;
        tag = new ParsedTag(tagName, isClosing, true, attributes);
        return true;
    }

    private static bool IsTagNameChar(char ch)
    {
        return char.IsLetterOrDigit(ch) || ch is '-' or ':';
    }

    private static (string Name, string Value)? SanitizeAttribute(string tagName, string attrName, string rawValue)
    {
        if (attrName.StartsWith("on", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (string.Equals(tagName, "a", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(attrName, "href", StringComparison.OrdinalIgnoreCase))
        {
            return ("href", SanitizeHref(rawValue));
        }

        if (!AllowedGlobalAttributes.Contains(attrName))
        {
            return null;
        }

        var lowerName = attrName.ToLowerInvariant();
        if (lowerName == "style")
        {
            var sanitizedStyle = SanitizeStyle(rawValue);
            return string.IsNullOrEmpty(sanitizedStyle) ? null : ("style", sanitizedStyle);
        }

        var decoded = DecodeRepeatedly(rawValue);
        return ("style" != lowerName) ? (lowerName, decoded) : null;
    }

    private static string SanitizeHref(string rawValue)
    {
        var decoded = DecodeRepeatedly(rawValue).Trim();
        var compact = RemoveControlAndWhitespace(decoded);
        if (string.IsNullOrEmpty(compact))
        {
            return "#";
        }

        if (compact.StartsWith('#') && !compact.Contains('<') && !compact.Contains('>'))
        {
            return compact;
        }

        if (compact.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) &&
            !compact.Contains("javascript:", StringComparison.OrdinalIgnoreCase) &&
            !compact.Contains('<') &&
            !compact.Contains('>'))
        {
            return decoded;
        }

        return "#";
    }

    private static string SanitizeStyle(string rawStyle)
    {
        var withoutComments = CssCommentRegex.Replace(DecodeRepeatedly(rawStyle), string.Empty);
        var declarations = withoutComments.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var safeDeclarations = new List<string>();

        foreach (var declaration in declarations)
        {
            var colonIndex = declaration.IndexOf(':');
            if (colonIndex <= 0 || colonIndex >= declaration.Length - 1)
            {
                continue;
            }

            var propName = declaration[..colonIndex].Trim().ToLowerInvariant();
            var propValue = declaration[(colonIndex + 1)..].Trim();
            if (!AllowedCssProperties.Contains(propName))
            {
                continue;
            }

            if (IsDangerousCssValue(propValue))
            {
                continue;
            }

            safeDeclarations.Add($"{propName}: {propValue}");
        }

        return string.Join("; ", safeDeclarations);
    }

    private static bool IsDangerousCssValue(string value)
    {
        var unescaped = CssEscapeRegex.Replace(value, string.Empty);
        var normalized = RemoveControlAndWhitespace(DecodeRepeatedly(unescaped));
        var rawCompact = RemoveControlAndWhitespace(value);

        return value.Contains('\\') ||
               value.Contains("/*", StringComparison.Ordinal) ||
               value.Contains('@') ||
               rawCompact.Contains("url(", StringComparison.OrdinalIgnoreCase) ||
               rawCompact.Contains("expression(", StringComparison.OrdinalIgnoreCase) ||
               rawCompact.Contains("javascript:", StringComparison.OrdinalIgnoreCase) ||
               rawCompact.Contains("vbscript:", StringComparison.OrdinalIgnoreCase) ||
               rawCompact.Contains("data:", StringComparison.OrdinalIgnoreCase) ||
               rawCompact.Contains("behavior:", StringComparison.OrdinalIgnoreCase) ||
               rawCompact.Contains("-moz-binding", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("url(", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("expression(", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("javascript:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("vbscript:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("data:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("http:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("https:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("file:", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("//", StringComparison.Ordinal);
    }

    private static string DecodeRepeatedly(string value)
    {
        var current = value;
        for (var i = 0; i < 3; i++)
        {
            var htmlDecoded = WebUtility.HtmlDecode(current);
            var urlDecoded = SafeUrlDecode(htmlDecoded);
            if (string.Equals(urlDecoded, current, StringComparison.Ordinal))
            {
                break;
            }

            current = urlDecoded;
        }

        return current;
    }

    private static string SafeUrlDecode(string value)
    {
        return value.Contains('%') ? WebUtility.UrlDecode(value) : value;
    }

    private static string RemoveControlAndWhitespace(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (!char.IsWhiteSpace(ch) && !char.IsControl(ch))
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    private readonly record struct ParsedTag(
        string Name,
        bool IsClosing,
        bool IsSelfClosing,
        List<(string Name, string Value)> Attributes);
}
