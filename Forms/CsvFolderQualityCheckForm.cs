using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class CsvFolderQualityCheckForm : Form
{
    private readonly IReadOnlyList<CsvFileQualityInfo> _fileQuality;
    private readonly string _emailColumnName;
    private readonly Label _summaryLabel = new()
    {
        AutoSize = true,
        MaximumSize = new Size(980, 0)
    };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
        RowHeadersVisible = false,
        ScrollBars = ScrollBars.Both
    };

    public CsvFolderQualityCheckForm(IReadOnlyList<CsvFileQualityInfo> fileQuality, string emailColumnName)
    {
        _fileQuality = fileQuality;
        _emailColumnName = emailColumnName;

        Text = "CSV Folder Quality Check";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1120, 620);

        BuildUi();
        UiStyle.ApplyFormTheme(this);
        LoadRows();
    }

    private void BuildUi()
    {
        _grid.Columns.Add("FileName", "File Name");
        _grid.Columns.Add("Rows", "Rows");
        _grid.Columns.Add("Columns", "Columns");
        _grid.Columns.Add("Delimiter", "Delimiter");
        _grid.Columns.Add("Encoding", "Encoding");
        _grid.Columns.Add("EmailColumn", "Email Column");
        _grid.Columns.Add("MissingColumns", "Missing Columns");
        _grid.Columns.Add("ExtraColumns", "Extra Columns");
        _grid.Columns.Add("RowFormatIssues", "Row Format Issues");
        _grid.Columns.Add("Warnings", "Warnings");
        _grid.Columns["FileName"]!.Width = 220;
        _grid.Columns["Rows"]!.Width = 70;
        _grid.Columns["Columns"]!.Width = 80;
        _grid.Columns["Delimiter"]!.Width = 80;
        _grid.Columns["Encoding"]!.Width = 140;
        _grid.Columns["EmailColumn"]!.Width = 120;
        _grid.Columns["MissingColumns"]!.Width = 260;
        _grid.Columns["ExtraColumns"]!.Width = 260;
        _grid.Columns["RowFormatIssues"]!.Width = 130;
        _grid.Columns["Warnings"]!.Width = 280;

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12)
        };
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        content.Controls.Add(_summaryLabel, 0, 0);
        content.Controls.Add(_grid, 0, 1);

        var closeButton = new Button { Text = "Close" };
        UiStyle.ApplyButtonStyle(closeButton);
        closeButton.Click += (_, _) => Close();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 64,
            Padding = new Padding(4, 4, 4, 14)
        };
        buttons.Controls.Add(closeButton);

        Controls.Add(content);
        Controls.Add(buttons);
    }

    private void LoadRows()
    {
        _grid.Rows.Clear();
        foreach (var file in _fileQuality)
        {
            var hasEmailColumn = HasEmailColumn(file);
            var rowIndex = _grid.Rows.Add(
                file.FileName,
                file.RowCount,
                file.ColumnCount,
                GetDelimiterText(file.Delimiter),
                file.EncodingName,
                hasEmailColumn ? "OK" : "Missing",
                JoinColumns(file.MissingColumns),
                JoinColumns(file.ExtraColumns),
                file.RowFormatIssueCount,
                JoinColumns(file.Warnings));

            var row = _grid.Rows[rowIndex];
            row.DefaultCellStyle.BackColor = file.HasWarning || !hasEmailColumn
                ? UiStyle.WarningSurface
                : UiStyle.SuccessSurface;
        }

        var warningCount = _fileQuality.Count(file => file.HasWarning || !HasEmailColumn(file));
        _summaryLabel.Text = warningCount == 0
            ? LocalizationService.T("All CSV files have matching basic structure.")
            : string.Format(
                LocalizationService.T("{0} CSV file(s) need review. Check missing columns, extra columns, row format issues, and email column."),
                warningCount);
    }

    private bool HasEmailColumn(CsvFileQualityInfo file)
    {
        return string.IsNullOrWhiteSpace(_emailColumnName) ||
               file.Headers.Contains(_emailColumnName, StringComparer.OrdinalIgnoreCase);
    }

    private static string JoinColumns(IReadOnlyList<string> columns)
    {
        return columns.Count == 0 ? "-" : string.Join(", ", columns);
    }

    private static string GetDelimiterText(char delimiter)
    {
        return delimiter switch
        {
            '\t' => "Tab",
            '*' => "Mixed",
            _ => delimiter.ToString()
        };
    }
}
