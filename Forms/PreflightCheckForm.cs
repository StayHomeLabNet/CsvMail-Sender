using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class PreflightCheckForm : Form
{
    private readonly IReadOnlyList<GeneratedMail> _mails;
    private readonly PreflightCheckResult _result;
    private readonly PreflightReportExporter _reportExporter = new();
    private readonly Label _lblSummary = new()
    {
        AutoSize = true,
        MaximumSize = new Size(1100, 0)
    };
    private readonly DataGridView _dgvIssues = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
        ScrollBars = ScrollBars.Both,
        RowHeadersVisible = false
    };

    public PreflightCheckForm(IReadOnlyList<GeneratedMail> mails)
    {
        _mails = mails;
        _result = new PreflightCheckService().Analyze(mails);

        Text = "Preflight Check";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 720);

        BuildUi();
        UiStyle.ApplyFormTheme(this);
        LoadIssues();
    }

    private void BuildUi()
    {
        _dgvIssues.Columns.Add("Severity", "Severity");
        _dgvIssues.Columns.Add("Category", "Category");
        _dgvIssues.Columns.Add("Rows", "Rows");
        _dgvIssues.Columns.Add("Target", "Target");
        _dgvIssues.Columns.Add("Details", "Details");
        _dgvIssues.Columns.Add("CauseColumn", "Cause");
        _dgvIssues.Columns.Add("FixSuggestion", "Fix Suggestion");
        _dgvIssues.Columns["Severity"]!.Width = 90;
        _dgvIssues.Columns["Category"]!.Width = 180;
        _dgvIssues.Columns["Rows"]!.Width = 140;
        _dgvIssues.Columns["Target"]!.Width = 220;
        _dgvIssues.Columns["Details"]!.Width = 360;
        _dgvIssues.Columns["CauseColumn"]!.Width = 220;
        _dgvIssues.Columns["FixSuggestion"]!.Width = 460;

        var contentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12)
        };
        contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        contentLayout.Controls.Add(_lblSummary, 0, 0);
        contentLayout.Controls.Add(_dgvIssues, 0, 1);

        var btnClose = new Button { Text = "Close" };
        var btnExportCsv = new Button { Text = "Export CSV" };
        var btnExportHtml = new Button { Text = "Export HTML" };
        UiStyle.ApplyButtonStyle(btnClose, btnExportCsv, btnExportHtml);
        btnClose.Click += (_, _) => Close();
        btnExportCsv.Click += (_, _) => ExportCsv();
        btnExportHtml.Click += (_, _) => ExportHtml();

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 64,
            Padding = new Padding(4, 4, 4, 14)
        };
        buttonPanel.Controls.Add(btnClose);
        buttonPanel.Controls.Add(btnExportHtml);
        buttonPanel.Controls.Add(btnExportCsv);

        Controls.Add(contentLayout);
        Controls.Add(buttonPanel);
    }

    private void LoadIssues()
    {
        _dgvIssues.Rows.Clear();
        foreach (var issue in _result.Issues)
        {
            var rowIndex = _dgvIssues.Rows.Add(
                LocalizationService.T(issue.Severity),
                LocalizationService.T(issue.Category),
                LocalizeRowLabel(issue.RowLabel),
                issue.Target,
                LocalizeIssueText(issue.Details),
                LocalizationService.T(issue.CauseColumn),
                LocalizeIssueText(issue.FixSuggestion));
            var row = _dgvIssues.Rows[rowIndex];
            row.DefaultCellStyle.BackColor = issue.Severity switch
            {
                "Error" => UiStyle.ErrorSurface,
                "Warning" => UiStyle.WarningSurface,
                _ => UiStyle.SuccessSurface
            };
        }

        var issueCounts = _result.Issues
            .GroupBy(issue => issue.Category)
            .OrderByDescending(group => group.Count())
            .Select(group => $"{LocalizationService.T(group.Key)}: {group.Count()}")
            .ToArray();

        _lblSummary.Text = _result.Issues.Count == 0
            ? string.Format(LocalizationService.T("Checked {0} mail(s). No preflight issues were detected."), _result.TotalMailCount)
            : string.Format(LocalizationService.T("Checked {0} mail(s). Found {1} issue(s). {2}"), _result.TotalMailCount, _result.Issues.Count, string.Join(" / ", issueCounts));
    }

    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files|*.csv|All files|*.*",
            FileName = $"dry_run_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _reportExporter.ExportCsv(dialog.FileName, _mails, _result);
            MessageBox.Show(LocalizationService.T("Dry run CSV report exported."), LocalizationService.T("Export CSV"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.T("Export CSV Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportHtml()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "HTML files|*.html|All files|*.*",
            FileName = $"dry_run_report_{DateTime.Now:yyyyMMdd_HHmmss}.html"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _reportExporter.ExportHtml(dialog.FileName, _mails, _result);
            MessageBox.Show(LocalizationService.T("Dry run HTML report exported."), LocalizationService.T("Export HTML"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.T("Export HTML Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string LocalizeIssueText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        var translated = LocalizationService.UserMessage(text);
        if (translated != text)
        {
            return translated;
        }

        if (text.StartsWith("Possible duplicate mail content. Rows:", StringComparison.OrdinalIgnoreCase))
        {
            return $"{LocalizationService.T("Duplicate Mail")}. {LocalizeRowLabel(text["Possible duplicate mail content. ".Length..])}";
        }

        if (text.StartsWith("Same recipient appears in multiple CSV files:", StringComparison.OrdinalIgnoreCase))
        {
            return text.Replace("Same recipient appears in multiple CSV files:", "同じ宛先が複数のCSVファイルに存在します:", StringComparison.OrdinalIgnoreCase);
        }

        if (text.StartsWith("Same To/Subject/Body was already sent", StringComparison.OrdinalIgnoreCase))
        {
            return text.Replace("Same To/Subject/Body was already sent", "同じ宛先/件名/本文はすでに送信されています", StringComparison.OrdinalIgnoreCase)
                .Replace("time(s). Latest success:", "回。最新の成功:", StringComparison.OrdinalIgnoreCase);
        }

        if (text.Contains(" mails target the same domain.", StringComparison.OrdinalIgnoreCase))
        {
            return text.Replace(" mails target the same domain.", " 件のメールが同じドメイン宛です。", StringComparison.OrdinalIgnoreCase);
        }

        if (text.StartsWith("Fill the CSV value(s) for:", StringComparison.OrdinalIgnoreCase))
        {
            return text.Replace("Fill the CSV value(s) for:", "CSVの値を入力してください:", StringComparison.OrdinalIgnoreCase)
                .Replace("If they are optional, remove the tag from the required part of the template.", "任意の場合は、テンプレートの必須指定からそのタグを外してください。", StringComparison.OrdinalIgnoreCase);
        }

        if (text.StartsWith("Make the template tag name match a CSV header", StringComparison.OrdinalIgnoreCase))
        {
            return text.Replace("Make the template tag name match a CSV header, or add the missing CSV column(s):", "テンプレートのタグ名をCSVヘッダーに合わせるか、不足しているCSV列を追加してください:", StringComparison.OrdinalIgnoreCase);
        }

        return text;
    }

    private static string LocalizeRowLabel(string text)
    {
        if (text.StartsWith("Rows ", StringComparison.OrdinalIgnoreCase))
        {
            return $"{LocalizationService.T("Rows")} {text["Rows ".Length..]}";
        }

        if (text.StartsWith("Row ", StringComparison.OrdinalIgnoreCase))
        {
            return $"{LocalizationService.T("Row")} {text["Row ".Length..]}";
        }

        return text;
    }
}
