namespace CsvMailSender.Services;

internal sealed class TemplateSyntaxValidator
{
    public IReadOnlyList<string> Validate(string text)
    {
        var errors = new List<string>();
        var stack = new Stack<ConditionalTag>();
        var index = 0;

        while (index < text.Length)
        {
            var tagStart = text.IndexOf("[[", index, StringComparison.Ordinal);
            if (tagStart < 0)
            {
                break;
            }

            var tagEnd = text.IndexOf("]]", tagStart + 2, StringComparison.Ordinal);
            if (tagEnd < 0)
            {
                errors.Add("Template syntax error: tag starting with [[ is missing closing ]].");
                break;
            }

            var tagName = text[(tagStart + 2)..tagEnd].Trim();
            if (tagName.StartsWith("if:", StringComparison.OrdinalIgnoreCase))
            {
                var condition = TemplateConditionExpression.Parse(tagName[3..]);
                if (!condition.IsValid)
                {
                    errors.Add("Template syntax error: [[if:...]] requires a CSV column name, or a comparison such as [[if:Language=JA]].");
                }

                stack.Push(new ConditionalTag(tagName[3..].Trim(), false));
            }
            else if (tagName.Equals("else", StringComparison.OrdinalIgnoreCase))
            {
                if (stack.Count == 0)
                {
                    errors.Add("Template syntax error: [[else]] appears without a matching [[if:...]].");
                }
                else
                {
                    var current = stack.Pop();
                    if (current.HasElse)
                    {
                        errors.Add($"Template syntax error: [[if:{current.Name}]] has more than one [[else]].");
                    }

                    stack.Push(current with { HasElse = true });
                }
            }
            else if (tagName.Equals("endif", StringComparison.OrdinalIgnoreCase))
            {
                if (stack.Count == 0)
                {
                    errors.Add("Template syntax error: [[endif]] appears without a matching [[if:...]].");
                }
                else
                {
                    stack.Pop();
                }
            }

            index = tagEnd + 2;
        }

        foreach (var tag in stack)
        {
            var name = string.IsNullOrWhiteSpace(tag.Name) ? "..." : tag.Name;
            errors.Add($"Template syntax error: [[if:{name}]] is missing matching [[endif]].");
        }

        return errors;
    }

    private sealed record ConditionalTag(string Name, bool HasElse);
}
