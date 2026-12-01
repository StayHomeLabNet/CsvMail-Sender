using CsvMailSender.Utils;

namespace CsvMailSender.Services;

internal sealed class GeneratedMailValidator
{
    public List<string> Validate(GeneratedMailValidationInput input)
    {
        var errors = new List<string>();
        if (!EmailValidator.IsValid(input.ToAddress))
        {
            errors.Add("Invalid email address.");
        }

        if (string.IsNullOrWhiteSpace(input.Subject))
        {
            errors.Add("Subject is empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Body))
        {
            errors.Add("Body is empty.");
        }

        AddInvalidRecipients(errors, "CC", input.CcAddresses);
        AddInvalidRecipients(errors, "BCC", input.BccAddresses);

        errors.AddRange(input.SyntaxErrors.Distinct(StringComparer.Ordinal));

        var unresolvedTags = input.MissingTags
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (unresolvedTags.Length > 0)
        {
            errors.Add($"Unknown CSV tags: {string.Join(", ", unresolvedTags)}");
        }

        var emptyValueTags = input.EmptyTags
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (emptyValueTags.Length > 0)
        {
            errors.Add($"Required tag values are empty: {string.Join(", ", emptyValueTags)}");
        }

        var unsafeAttachmentPaths = input.UnsafeAttachmentPaths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (unsafeAttachmentPaths.Length > 0)
        {
            errors.Add($"Blocked unsafe attachment path(s): {string.Join(", ", unsafeAttachmentPaths)}");
        }

        var missingAttachmentPaths = input.AttachmentPaths
            .Where(path => !File.Exists(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (missingAttachmentPaths.Length > 0)
        {
            errors.Add($"Attachment files not found: {string.Join(", ", missingAttachmentPaths)}");
        }

        return errors;
    }

    private static void AddInvalidRecipients(List<string> errors, string label, IEnumerable<string> addresses)
    {
        var invalidAddresses = addresses
            .Where(address => !EmailValidator.IsValid(address))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (invalidAddresses.Length > 0)
        {
            errors.Add($"Invalid {label} address(es): {string.Join(", ", invalidAddresses)}");
        }
    }
}

internal sealed record GeneratedMailValidationInput(
    string ToAddress,
    IReadOnlyList<string> CcAddresses,
    IReadOnlyList<string> BccAddresses,
    string Subject,
    string Body,
    IReadOnlyList<string> AttachmentPaths,
    IReadOnlyList<string> UnsafeAttachmentPaths,
    IReadOnlyList<string> MissingTags,
    IReadOnlyList<string> EmptyTags,
    IReadOnlyList<string> SyntaxErrors);
