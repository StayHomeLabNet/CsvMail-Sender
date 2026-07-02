using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class CsvPreviewForm : Form
{
    public CsvPreviewForm(CsvDataSet dataSet)
    {
        Text = "CSV Preview";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(900, 500);

        var dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
        };

        dgv.Columns.Add("RowNumber", "Row");
        if (dataSet.IsFolderSource)
        {
            dgv.Columns.Add("SourceFile", "Source File");
        }

        foreach (var columnName in dataSet.Headers)
        {
            dgv.Columns.Add(columnName, columnName);
        }

        foreach (var row in dataSet.Rows)
        {
            var values = new List<object> { row.RowNumber };
            if (dataSet.IsFolderSource)
            {
                values.Add(Path.GetFileName(row.SourceFilePath));
            }

            values.AddRange(dataSet.Headers.Select(columnName => row.Values.TryGetValue(columnName, out var value) ? value : string.Empty));
            dgv.Rows.Add(values.ToArray());
        }

        var headerLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MinimumSize = new Size(0, 48),
            Padding = new Padding(10, 10, 10, 12),
            MaximumSize = new Size(860, 0),
            Text = dataSet.IsFolderSource
                ? $"{LocalizationService.T("Folder")}: {dataSet.FilePath}    {LocalizationService.T("Files")}: {dataSet.SourceFileCount}    {LocalizationService.T("Delimiter")}: {GetDelimiterText(dataSet)}    {LocalizationService.T("Rows")}: {dataSet.Rows.Count}"
                : $"{LocalizationService.T("File")}: {Path.GetFileName(dataSet.FilePath)}    {LocalizationService.T("Delimiter")}: {GetDelimiterText(dataSet)}    {LocalizationService.T("Rows")}: {dataSet.Rows.Count}"
        };

        var btnClose = new Button { Text = "Close", Dock = DockStyle.Bottom, Height = 44 };
        UiStyle.ApplyButtonStyle(btnClose);
        btnClose.Click += (_, _) => Close();

        Controls.Add(dgv);
        Controls.Add(btnClose);
        Controls.Add(headerLabel);
        UiStyle.ApplyFormTheme(this);
    }

    private static string GetDelimiterText(CsvDataSet dataSet)
    {
        return dataSet.Delimiter == '*' ? LocalizationService.T("Mixed") : dataSet.Delimiter.ToString();
    }
}
