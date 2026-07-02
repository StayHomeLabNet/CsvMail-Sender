using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class TemplateConditionExpression
{
    private TemplateConditionExpression(string columnName, string? expectedValue, bool negate)
    {
        ColumnName = columnName;
        ExpectedValue = expectedValue;
        Negate = negate;
    }

    public string ColumnName { get; }
    public string? ExpectedValue { get; }
    public bool Negate { get; }

    public static TemplateConditionExpression Parse(string text)
    {
        var expression = text.Trim();
        var notEqualsIndex = expression.IndexOf("!=", StringComparison.Ordinal);
        if (notEqualsIndex >= 0)
        {
            return new TemplateConditionExpression(
                expression[..notEqualsIndex].Trim(),
                expression[(notEqualsIndex + 2)..].Trim(),
                negate: true);
        }

        var equalsIndex = expression.IndexOf('=', StringComparison.Ordinal);
        if (equalsIndex >= 0)
        {
            return new TemplateConditionExpression(
                expression[..equalsIndex].Trim(),
                expression[(equalsIndex + 1)..].Trim(),
                negate: false);
        }

        return new TemplateConditionExpression(expression, expectedValue: null, negate: false);
    }

    public bool HasValueComparison => ExpectedValue is not null;

    public bool IsValid => !string.IsNullOrWhiteSpace(ColumnName) &&
                           (!HasValueComparison || !string.IsNullOrWhiteSpace(ExpectedValue));

    public bool Evaluate(CsvRowData row, List<string> missingTags)
    {
        if (!row.Values.TryGetValue(ColumnName, out var actualValue))
        {
            missingTags.Add(ColumnName);
            actualValue = string.Empty;
        }

        if (!HasValueComparison)
        {
            return !string.IsNullOrWhiteSpace(actualValue);
        }

        var matched = string.Equals(actualValue.Trim(), ExpectedValue, StringComparison.OrdinalIgnoreCase);
        return Negate ? !matched : matched;
    }
}
