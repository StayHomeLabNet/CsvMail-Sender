using System.Net;
using System.Text.RegularExpressions;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class TemplateTextRenderer
{
    private static readonly Regex TagRegex = new(@"\[\[(?<name>.+?)\]\]", RegexOptions.Compiled);
    private readonly TemplateConditionalResolver _conditionalResolver = new();
    private readonly TemplateSyntaxValidator _syntaxValidator = new();

    public RenderedTemplateText Render(string text, CsvRowData row, bool encodeHtmlValues = false)
    {
        var missingTags = new List<string>();
        var emptyTags = new List<string>();
        var syntaxErrors = _syntaxValidator.Validate(text);
        var resolvedConditionals = _conditionalResolver.Resolve(text, row, missingTags);
        var renderedText = ReplaceTags(resolvedConditionals, row, missingTags, emptyTags, encodeHtmlValues);

        return new RenderedTemplateText(
            renderedText,
            missingTags.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            emptyTags.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            syntaxErrors);
    }

    public IEnumerable<string> ExtractTags(string text)
    {
        return TagRegex.Matches(text)
            .Select(match => match.Groups["name"].Value.Trim())
            .Where(name => !IsConditionalControlTag(name))
            .Select(name => name.StartsWith("if:", StringComparison.OrdinalIgnoreCase)
                ? TemplateConditionExpression.Parse(name[3..]).ColumnName
                : name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static string ReplaceTags(string text, CsvRowData row, List<string> missingTags, List<string> emptyTags, bool encodeHtmlValues)
    {
        return TagRegex.Replace(text, match =>
        {
            var key = match.Groups["name"].Value.Trim();
            if (IsConditionalControlTag(key) || key.StartsWith("if:", StringComparison.OrdinalIgnoreCase))
            {
                return match.Value;
            }

            if (row.Values.TryGetValue(key, out var value))
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    emptyTags.Add(key);
                }

                return encodeHtmlValues ? WebUtility.HtmlEncode(value) : value;
            }

            missingTags.Add(key);
            return encodeHtmlValues ? WebUtility.HtmlEncode(match.Value) : match.Value;
        });
    }

    private static bool IsConditionalControlTag(string tagName)
    {
        return tagName.Equals("else", StringComparison.OrdinalIgnoreCase) ||
               tagName.Equals("endif", StringComparison.OrdinalIgnoreCase);
    }
}

internal sealed record RenderedTemplateText(
    string Text,
    IReadOnlyList<string> MissingTags,
    IReadOnlyList<string> EmptyTags,
    IReadOnlyList<string> SyntaxErrors);
