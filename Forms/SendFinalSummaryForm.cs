using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class SendFinalSummaryForm : Form
{
    private readonly SendFinalSummary _summary;
    private readonly string _continueButtonText;
    private readonly string _titleText;

    public SendFinalSummaryForm(
        SendFinalSummary summary,
        string continueButtonText = "Start Send",
        string titleText = "Review this summary before starting the send.")
    {
        _summary = summary;
        _continueButtonText = continueButtonText;
        _titleText = titleText;

        Text = "Final Send Summary";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(760, 560);
        MinimizeBox = false;
        MaximizeBox = false;

        BuildUi();
        UiStyle.ApplyFormTheme(this);
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(16)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label
        {
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Text = _titleText
        };

        var summaryGrid = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            Margin = new Padding(0, 12, 0, 12)
        };
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        AddSummaryRow(summaryGrid, "Send count", _summary.TotalSendCount.ToString());
        AddSummaryRow(summaryGrid, "Error issues", _summary.ErrorIssueCount.ToString());
        AddSummaryRow(summaryGrid, "Warning issues", _summary.WarningIssueCount.ToString());
        AddSummaryRow(summaryGrid, "Duplicate issues", _summary.DuplicateIssueCount.ToString());
        AddSummaryRow(summaryGrid, "No attachments", _summary.NoAttachmentCount.ToString());
        AddSummaryRow(summaryGrid, "Top domains", BuildTopDomainText());

        var issueBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Text = BuildIssueText()
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 54,
            Padding = new Padding(0, 10, 0, 0)
        };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var btnContinue = new Button { Text = _continueButtonText };
        UiStyle.ApplyButtonStyle(btnCancel, btnContinue);
        btnContinue.Enabled = _summary.ErrorIssueCount == 0;
        btnContinue.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(btnCancel);
        buttons.Controls.Add(btnContinue);

        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(summaryGrid, 0, 1);
        layout.Controls.Add(issueBox, 0, 2);
        layout.Controls.Add(buttons, 0, 3);
        Controls.Add(layout);
        AcceptButton = btnContinue.Enabled ? btnContinue : null;
        CancelButton = btnCancel;
    }

    private static void AddSummaryRow(TableLayoutPanel layout, string label, string value)
    {
        var row = layout.RowCount++;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 4, 16, 4) }, 0, row);
        layout.Controls.Add(new Label { Text = value, AutoSize = true, Padding = new Padding(0, 4, 0, 4) }, 1, row);
    }

    private string BuildTopDomainText()
    {
        return _summary.TopDomains.Count == 0
            ? LocalizationService.T("None")
            : string.Join(", ", _summary.TopDomains.Select(item => $"{item.Domain}: {item.Count}"));
    }

    private string BuildIssueText()
    {
        if (_summary.BlockingIssues.Count == 0)
        {
            return LocalizationService.T("No blocking error issues were found in the selected mails.");
        }

        var lines = new List<string>
        {
            LocalizationService.T("Blocking error issues:"),
            string.Empty
        };
        lines.AddRange(_summary.BlockingIssues.Select(issue =>
            $"{issue.RowLabel} / {LocalizationService.T(issue.Category)} / {issue.Target}{Environment.NewLine}{LocalizationService.T("Cause")}: {LocalizationService.T(issue.CauseColumn)}{Environment.NewLine}{LocalizationService.T("Fix")}: {LocalizationService.UserMessage(issue.FixSuggestion)}"));
        return string.Join(Environment.NewLine + Environment.NewLine, lines);
    }
}
