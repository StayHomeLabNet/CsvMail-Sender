using System.Text;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal static class CsvParser
{
    public static char ResolveDelimiter(string headerLine, CsvDelimiterMode mode)
    {
        return mode switch
        {
            CsvDelimiterMode.Comma => ',',
            CsvDelimiterMode.Tab => '\t',
            CsvDelimiterMode.Pipe => '|',
            CsvDelimiterMode.Semicolon => ';',
            _ => DetectDelimiter(headerLine)
        };
    }

    public static char ResolveEffectiveDelimiter(string headerLine, CsvDelimiterMode mode)
    {
        var requestedDelimiter = ResolveDelimiter(headerLine, mode);
        var requestedHeaderCount = ParseRecord(headerLine, requestedDelimiter).Length;
        if (requestedHeaderCount > 1)
        {
            return requestedDelimiter;
        }

        var detectedDelimiter = DetectDelimiter(headerLine);
        return detectedDelimiter != requestedDelimiter &&
               CountDelimiterOutsideQuotes(headerLine, detectedDelimiter) > 0
            ? detectedDelimiter
            : requestedDelimiter;
    }

    public static IEnumerable<CsvRecord> ReadRecords(string text)
    {
        var record = new StringBuilder();
        var inQuotes = false;
        var currentLine = 1;
        var recordStartLine = 1;

        for (var index = 0; index < text.Length; index++)
        {
            var ch = text[index];
            if (ch == '\r' || ch == '\n')
            {
                if (inQuotes)
                {
                    record.Append(ch);
                    if (ch == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        record.Append(text[index + 1]);
                        index++;
                    }

                    currentLine++;
                    continue;
                }

                yield return new CsvRecord(record.ToString(), recordStartLine);
                record.Clear();
                if (ch == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                currentLine++;
                recordStartLine = currentLine;
                continue;
            }

            if (ch == '"')
            {
                record.Append(ch);
                if (inQuotes && index + 1 < text.Length && text[index + 1] == '"')
                {
                    record.Append(text[index + 1]);
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            record.Append(ch);
        }

        if (inQuotes)
        {
            throw new InvalidOperationException($"CSV format error at line {recordStartLine}: Quoted field was not closed.");
        }

        if (record.Length > 0)
        {
            yield return new CsvRecord(record.ToString(), recordStartLine);
        }
    }

    public static string[] ParseRecord(string record, char delimiter, int physicalLineNumber = 1)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var inQuotes = false;
        var cellWasQuoted = false;
        var quotedFieldClosed = false;

        for (var index = 0; index < record.Length; index++)
        {
            var ch = record[index];
            if (ch == '"')
            {
                if (inQuotes && index + 1 < record.Length && record[index + 1] == '"')
                {
                    cell.Append('"');
                    index++;
                }
                else if (!inQuotes && cell.ToString().Trim().Length == 0)
                {
                    inQuotes = true;
                    cellWasQuoted = true;
                    cell.Clear();
                }
                else if (inQuotes)
                {
                    inQuotes = false;
                    quotedFieldClosed = true;
                }
                else
                {
                    cell.Append(ch);
                }
            }
            else if (ch == delimiter && !inQuotes)
            {
                cells.Add(FinishCell(cell, cellWasQuoted));
                cell.Clear();
                cellWasQuoted = false;
                quotedFieldClosed = false;
            }
            else
            {
                if (quotedFieldClosed && !char.IsWhiteSpace(ch))
                {
                    throw new InvalidOperationException($"CSV format error at line {physicalLineNumber}: Unexpected character after closing quote.");
                }

                cell.Append(ch);
            }
        }

        if (inQuotes)
        {
            throw new InvalidOperationException($"CSV format error at line {physicalLineNumber}: Quoted field was not closed.");
        }

        cells.Add(FinishCell(cell, cellWasQuoted));
        return cells.ToArray();
    }

    private static char DetectDelimiter(string headerLine)
    {
        var candidates = new Dictionary<char, int>
        {
            [','] = CountDelimiterOutsideQuotes(headerLine, ','),
            ['\t'] = CountDelimiterOutsideQuotes(headerLine, '\t'),
            ['|'] = CountDelimiterOutsideQuotes(headerLine, '|'),
            [';'] = CountDelimiterOutsideQuotes(headerLine, ';')
        };

        var result = candidates.OrderByDescending(pair => pair.Value).First();
        return result.Value > 0 ? result.Key : ',';
    }

    private static int CountDelimiterOutsideQuotes(string record, char delimiter)
    {
        var count = 0;
        var inQuotes = false;

        for (var index = 0; index < record.Length; index++)
        {
            var ch = record[index];
            if (ch == '"')
            {
                if (inQuotes && index + 1 < record.Length && record[index + 1] == '"')
                {
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == delimiter && !inQuotes)
            {
                count++;
            }
        }

        return count;
    }

    private static string FinishCell(StringBuilder cell, bool cellWasQuoted)
    {
        var value = cell.ToString();
        return cellWasQuoted ? value.TrimEnd() : value.Trim();
    }
}

internal sealed record CsvRecord(string Text, int StartLine);
