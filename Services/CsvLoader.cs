using System.Text;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class CsvLoader
{
    private const long LargeFileWarningBytes = 10 * 1024 * 1024;
    private const int LargeRowCountWarningThreshold = 10000;

    public CsvDataSet Load(string filePath, CsvDelimiterMode delimiterMode)
    {
        var bytes = File.ReadAllBytes(filePath);
        var encoding = CsvEncodingDetector.Detect(bytes);
        var text = encoding.GetString(bytes).TrimStart('\uFEFF');
        var firstHeaderLine = CsvParser.PeekFirstNonEmptyRecordText(text);
        if (string.IsNullOrWhiteSpace(firstHeaderLine))
        {
            throw new InvalidOperationException("CSV file is empty.");
        }

        var delimiter = CsvParser.ResolveEffectiveDelimiter(firstHeaderLine, delimiterMode);
        var records = CsvParser.ParseRecords(text, delimiter);
        if (records.Count == 0)
        {
            throw new InvalidOperationException("CSV file is empty.");
        }

        var headers = records[0].Cells;
        if (headers.Length == 0)
        {
            throw new InvalidOperationException("Failed to read the CSV header.");
        }

        var emptyHeaderIndexes = headers
            .Select((header, index) => new { Header = header, Index = index + 1 })
            .Where(item => string.IsNullOrWhiteSpace(item.Header))
            .Select(item => item.Index)
            .ToArray();
        if (emptyHeaderIndexes.Length > 0)
        {
            throw new InvalidOperationException($"CSV header contains empty column name(s): {string.Join(", ", emptyHeaderIndexes)}.");
        }

        var duplicateHeaders = GetDuplicateHeaders(headers);
        if (duplicateHeaders.Length > 0)
        {
            throw new InvalidOperationException($"CSV header contains duplicate column name(s): {string.Join(", ", duplicateHeaders)}.");
        }

        var rows = new List<CsvRowData>();
        var rowFormatIssueCount = 0;
        for (var index = 1; index < records.Count; index++)
        {
            var cells = records[index].Cells;
            if (cells.Length != headers.Length)
            {
                rowFormatIssueCount++;
            }

            var row = new CsvRowData
            {
                RowNumber = index,
                SourceFilePath = filePath
            };
            for (var headerIndex = 0; headerIndex < headers.Length; headerIndex++)
            {
                row.Values[headers[headerIndex]] = headerIndex < cells.Length ? cells[headerIndex] : string.Empty;
            }

            rows.Add(row);
        }

        return new CsvDataSet
        {
            FilePath = filePath,
            SourceFileCount = 1,
            Delimiter = delimiter,
            EncodingName = GetEncodingDisplayName(encoding),
            Headers = headers,
            Rows = rows,
            FileQuality =
            [
                new CsvFileQualityInfo
                {
                    FilePath = filePath,
                    RowCount = rows.Count,
                    ColumnCount = headers.Length,
                    FileSizeBytes = bytes.LongLength,
                    Delimiter = delimiter,
                    EncodingName = GetEncodingDisplayName(encoding),
                    Headers = headers.ToList(),
                    RowFormatIssueCount = rowFormatIssueCount,
                    Warnings = BuildSizeWarnings(bytes.LongLength, rows.Count)
                }
            ]
        };
    }

    public CsvDataSet LoadFolder(string folderPath, CsvDelimiterMode delimiterMode)
    {
        var csvFiles = Directory
            .EnumerateFiles(folderPath, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        if (csvFiles.Length == 0)
        {
            throw new InvalidOperationException("No CSV files were found in the selected folder.");
        }

        var dataSets = csvFiles.Select(path => Load(path, delimiterMode)).ToArray();
        var headers = dataSets
            .SelectMany(dataSet => dataSet.Headers)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var rows = new List<CsvRowData>();
        foreach (var dataSet in dataSets)
        {
            foreach (var sourceRow in dataSet.Rows)
            {
                var row = new CsvRowData
                {
                    RowNumber = rows.Count + 1,
                    SourceFilePath = sourceRow.SourceFilePath,
                    Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                };

                foreach (var header in headers)
                {
                    row.Values[header] = sourceRow.Values.TryGetValue(header, out var value) ? value : string.Empty;
                }

                rows.Add(row);
            }
        }

        var referenceHeaders = dataSets[0].Headers;

        return new CsvDataSet
        {
            FilePath = folderPath,
            IsFolderSource = true,
            SourceFileCount = csvFiles.Length,
            Delimiter = dataSets.Select(dataSet => dataSet.Delimiter).Distinct().Count() == 1 ? dataSets[0].Delimiter : '*',
            EncodingName = GetMergedEncodingName(dataSets),
            Headers = headers,
            Rows = rows,
            FileQuality = dataSets
                .Select(dataSet => BuildFileQuality(dataSet, referenceHeaders))
                .ToList()
        };
    }

    private static CsvFileQualityInfo BuildFileQuality(CsvDataSet dataSet, IReadOnlyList<string> referenceHeaders)
    {
        return new CsvFileQualityInfo
        {
            FilePath = dataSet.FilePath,
            RowCount = dataSet.Rows.Count,
            ColumnCount = dataSet.Headers.Length,
            FileSizeBytes = dataSet.FileQuality.FirstOrDefault()?.FileSizeBytes ?? 0,
            Delimiter = dataSet.Delimiter,
            EncodingName = dataSet.EncodingName,
            Headers = dataSet.Headers.ToList(),
            MissingColumns = referenceHeaders
                .Where(header => !dataSet.Headers.Contains(header, StringComparer.OrdinalIgnoreCase))
                .ToList(),
            ExtraColumns = dataSet.Headers
                .Where(header => !referenceHeaders.Contains(header, StringComparer.OrdinalIgnoreCase))
                .ToList(),
            RowFormatIssueCount = dataSet.FileQuality.FirstOrDefault()?.RowFormatIssueCount ?? 0,
            Warnings = dataSet.FileQuality.FirstOrDefault()?.Warnings ?? []
        };
    }

    private static List<string> BuildSizeWarnings(long fileSizeBytes, int rowCount)
    {
        var warnings = new List<string>();
        if (fileSizeBytes >= LargeFileWarningBytes)
        {
            warnings.Add($"Large file: {FormatFileSize(fileSizeBytes)}.");
        }

        if (rowCount >= LargeRowCountWarningThreshold)
        {
            warnings.Add($"Large row count: {rowCount:N0} rows.");
        }

        return warnings;
    }

    private static string FormatFileSize(long bytes)
    {
        return bytes >= 1024 * 1024
            ? $"{bytes / 1024d / 1024d:0.#} MB"
            : $"{bytes / 1024d:0.#} KB";
    }

    public static char ResolveDelimiter(string headerLine, CsvDelimiterMode mode)
    {
        return CsvParser.ResolveDelimiter(headerLine, mode);
    }

    private static string GetEncodingDisplayName(Encoding encoding)
    {
        return encoding.CodePage switch
        {
            65001 => "UTF-8",
            1200 => "UTF-16 LE",
            1201 => "UTF-16 BE",
            12000 => "UTF-32 LE",
            12001 => "UTF-32 BE",
            932 => "Shift-JIS (CP932)",
            51932 => "EUC-JP",
            50220 => "ISO-2022-JP",
            _ => encoding.WebName
        };
    }

    private static string GetMergedEncodingName(IReadOnlyList<CsvDataSet> dataSets)
    {
        var encodingNames = dataSets
            .Select(dataSet => dataSet.EncodingName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return encodingNames.Length == 1
            ? encodingNames[0]
            : $"Mixed: {string.Join(", ", encodingNames)}";
    }

    private static string[] GetDuplicateHeaders(IReadOnlyList<string> headers)
    {
        return headers
            .Select(header => header.Trim())
            .Where(header => !string.IsNullOrWhiteSpace(header))
            .GroupBy(header => header, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.First())
            .ToArray();
    }

}
