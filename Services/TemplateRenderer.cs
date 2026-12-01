using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class TemplateRenderer
{
    private readonly TemplateTextRenderer _textRenderer = new();
    private readonly TemplateRecipientResolver _recipientResolver = new();
    private readonly TemplateAttachmentResolver _attachmentResolver = new();
    private readonly GeneratedMailValidator _validator = new();

    public GeneratedMail Render(CsvRowData row, MailTemplate template, string emailColumnName)
    {
        var subject = _textRenderer.Render(template.Subject, row);
        var body = _textRenderer.Render(template.Body, row, encodeHtmlValues: template.BodyFormat == MailBodyFormat.Html);
        var fixedCcAddresses = _textRenderer.Render(template.CcAddresses, row);
        var fixedBccAddresses = _textRenderer.Render(template.BccAddresses, row);
        var toAddress = _recipientResolver.ResolveToAddress(row, emailColumnName);
        var ccAddresses = _recipientResolver.ResolveCcAddresses(fixedCcAddresses.Text, template, row);
        var bccAddresses = _recipientResolver.ResolveBccAddresses(fixedBccAddresses.Text, template, row);
        var resolvedAttachments = _attachmentResolver.ResolveAttachments(row, template);
        var attachmentPaths = resolvedAttachments.AttachmentPaths;
        var requiredTags = (template.RequiredTags ?? [])
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var emptyRequiredTags = subject.EmptyTags
            .Concat(fixedCcAddresses.EmptyTags)
            .Concat(fixedBccAddresses.EmptyTags)
            .Concat(body.EmptyTags)
            .Where(requiredTags.Contains)
            .ToArray();
        var errors = _validator.Validate(new GeneratedMailValidationInput(
            toAddress,
            ccAddresses,
            bccAddresses,
            subject.Text,
            body.Text,
            attachmentPaths,
            resolvedAttachments.UnsafeAttachmentPaths,
            subject.MissingTags.Concat(fixedCcAddresses.MissingTags).Concat(fixedBccAddresses.MissingTags).Concat(body.MissingTags).ToArray(),
            emptyRequiredTags,
            subject.SyntaxErrors.Concat(fixedCcAddresses.SyntaxErrors).Concat(fixedBccAddresses.SyntaxErrors).Concat(body.SyntaxErrors).ToArray()));

        return new GeneratedMail
        {
            RowNumber = row.RowNumber,
            SourceFilePath = row.SourceFilePath,
            SourceValues = new Dictionary<string, string>(row.Values, StringComparer.OrdinalIgnoreCase),
            ToAddress = toAddress,
            CcAddresses = ccAddresses,
            BccAddresses = bccAddresses,
            Subject = subject.Text,
            Body = body.Text,
            BodyFormat = template.BodyFormat,
            AttachmentPaths = attachmentPaths,
            IsValid = errors.Count == 0,
            ValidationErrors = errors,
            ErrorMessage = string.Join(Environment.NewLine, errors)
        };
    }

    public IEnumerable<string> ExtractTags(string text)
    {
        return _textRenderer.ExtractTags(text);
    }
}
