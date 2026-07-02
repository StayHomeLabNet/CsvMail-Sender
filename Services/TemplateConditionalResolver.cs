using System.Text;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class TemplateConditionalResolver
{
    public string Resolve(string text, CsvRowData row, List<string> missingTags)
    {
        var result = new StringBuilder();
        var index = 0;

        while (index < text.Length)
        {
            var tagStart = text.IndexOf("[[", index, StringComparison.Ordinal);
            if (tagStart < 0)
            {
                result.Append(text, index, text.Length - index);
                break;
            }

            var tagEnd = text.IndexOf("]]", tagStart + 2, StringComparison.Ordinal);
            if (tagEnd < 0)
            {
                result.Append(text, index, text.Length - index);
                break;
            }

            result.Append(text, index, tagStart - index);
            var tagName = text[(tagStart + 2)..tagEnd].Trim();
            if (!tagName.StartsWith("if:", StringComparison.OrdinalIgnoreCase))
            {
                result.Append(text, tagStart, tagEnd + 2 - tagStart);
                index = tagEnd + 2;
                continue;
            }

            var condition = TemplateConditionExpression.Parse(tagName[3..]);
            var bounds = FindBounds(text, tagEnd + 2);
            if (bounds is null)
            {
                result.Append(text, tagStart, tagEnd + 2 - tagStart);
                index = tagEnd + 2;
                continue;
            }

            var thenEnd = bounds.Value.ElseStart >= 0 ? bounds.Value.ElseStart : bounds.Value.EndIfStart;
            var thenText = text[(tagEnd + 2)..thenEnd];
            var elseText = bounds.Value.ElseStart >= 0
                ? text[bounds.Value.ElseEnd..bounds.Value.EndIfStart]
                : string.Empty;

            var selectedText = condition.Evaluate(row, missingTags) ? thenText : elseText;
            result.Append(Resolve(selectedText, row, missingTags));
            index = bounds.Value.EndIfEnd;
        }

        return result.ToString();
    }

    private static ConditionalBounds? FindBounds(string text, int startIndex)
    {
        var depth = 0;
        var index = startIndex;
        var elseStart = -1;
        var elseEnd = -1;

        while (index < text.Length)
        {
            var tagStart = text.IndexOf("[[", index, StringComparison.Ordinal);
            if (tagStart < 0)
            {
                return null;
            }

            var tagEnd = text.IndexOf("]]", tagStart + 2, StringComparison.Ordinal);
            if (tagEnd < 0)
            {
                return null;
            }

            var tagName = text[(tagStart + 2)..tagEnd].Trim();
            if (tagName.StartsWith("if:", StringComparison.OrdinalIgnoreCase))
            {
                depth++;
            }
            else if (tagName.Equals("endif", StringComparison.OrdinalIgnoreCase))
            {
                if (depth == 0)
                {
                    return new ConditionalBounds(elseStart, elseEnd, tagStart, tagEnd + 2);
                }

                depth--;
            }
            else if (tagName.Equals("else", StringComparison.OrdinalIgnoreCase) && depth == 0 && elseStart < 0)
            {
                elseStart = tagStart;
                elseEnd = tagEnd + 2;
            }

            index = tagEnd + 2;
        }

        return null;
    }

    private readonly record struct ConditionalBounds(
        int ElseStart,
        int ElseEnd,
        int EndIfStart,
        int EndIfEnd);
}
