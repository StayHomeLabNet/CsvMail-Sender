using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class CsvSelectionService
{
    public CsvDataSet ApplySourceFileSelection(CsvDataSet loadedCsv, IReadOnlySet<string> selectedFiles)
    {
        if (!loadedCsv.IsFolderSource)
        {
            return loadedCsv;
        }

        var rows = loadedCsv.Rows
            .Where(row => selectedFiles.Contains(row.SourceFilePath))
            .Select((row, index) => new CsvRowData
            {
                RowNumber = index + 1,
                SourceFilePath = row.SourceFilePath,
                Values = new Dictionary<string, string>(row.Values, StringComparer.OrdinalIgnoreCase)
            })
            .ToList();

        var filteredFileQuality = (loadedCsv.FileQuality ?? [])
            .Where(quality => selectedFiles.Contains(quality.FilePath))
            .ToList();

        return new CsvDataSet
        {
            FilePath = loadedCsv.FilePath,
            IsFolderSource = true,
            SourceFileCount = selectedFiles.Count,
            Delimiter = loadedCsv.Delimiter,
            EncodingName = loadedCsv.EncodingName,
            Headers = loadedCsv.Headers,
            Rows = rows,
            FileQuality = filteredFileQuality
        };
    }

    public IReadOnlyList<CsvSourceFileSelection> BuildSourceFileSelections(
        CsvDataSet loadedCsv,
        IReadOnlySet<string> filesBeforeReload,
        IReadOnlySet<string> selectedBeforeReload,
        bool preserveExistingSelection)
    {
        if (!loadedCsv.IsFolderSource)
        {
            return [];
        }

        return loadedCsv.Rows
            .Select(row => row.SourceFilePath)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase)
            .Select(sourceFile =>
            {
                var isNewFile = preserveExistingSelection && !filesBeforeReload.Contains(sourceFile);
                var isChecked = !preserveExistingSelection || isNewFile || selectedBeforeReload.Contains(sourceFile);
                return new CsvSourceFileSelection(sourceFile, isChecked);
            })
            .ToList();
    }
}

public sealed record CsvSourceFileSelection(string FilePath, bool IsChecked);
