using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class MailPreviewSelectionService
{
    public MailSelectionResult Validate(IReadOnlyList<GeneratedMail> selectedMails)
    {
        if (selectedMails.Count == 0)
        {
            return MailSelectionResult.Empty;
        }

        var invalidSelected = selectedMails.Where(mail => !mail.IsValid).ToList();
        if (invalidSelected.Count > 0)
        {
            return MailSelectionResult.Invalid(invalidSelected, BuildInvalidRowsMessage(invalidSelected));
        }

        return MailSelectionResult.Valid(selectedMails);
    }

    private static string BuildInvalidRowsMessage(IReadOnlyList<GeneratedMail> invalidMails)
    {
        var firstErrors = invalidMails
            .Take(5)
            .Select(mail => $"{LocalizationService.T("Row")} {mail.RowNumber}: {string.Join(" / ", mail.ValidationErrors.Select(LocalizationService.UserMessage))}");
        var header = string.Format(
            LocalizationService.T("Uncheck or fix the {0} invalid selected row(s) before sending."),
            invalidMails.Count);
        return $"{header}{Environment.NewLine}{Environment.NewLine}{string.Join(Environment.NewLine, firstErrors)}";
    }
}

public sealed class MailSelectionResult
{
    private MailSelectionResult(
        MailSelectionState state,
        IReadOnlyList<GeneratedMail> mails,
        IReadOnlyList<GeneratedMail> invalidMails,
        string message)
    {
        State = state;
        Mails = mails;
        InvalidMails = invalidMails;
        Message = message;
    }

    public MailSelectionState State { get; }
    public IReadOnlyList<GeneratedMail> Mails { get; }
    public IReadOnlyList<GeneratedMail> InvalidMails { get; }
    public string Message { get; }

    public static MailSelectionResult Empty => new(MailSelectionState.Empty, [], [], LocalizationService.T("Please check at least one row to send."));

    public static MailSelectionResult Valid(IReadOnlyList<GeneratedMail> mails)
    {
        return new(MailSelectionState.Valid, mails, [], string.Empty);
    }

    public static MailSelectionResult Invalid(IReadOnlyList<GeneratedMail> invalidMails, string message)
    {
        return new(MailSelectionState.Invalid, [], invalidMails, message);
    }
}

public enum MailSelectionState
{
    Valid,
    Empty,
    Invalid
}
