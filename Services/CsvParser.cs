using System.Text;
using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal static class CsvParser
{
    private enum CellParseState
    {
        BeforeCell,
        InUnquotedCell,
        InQuotedCell,
        AfterClosingQuote
    }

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

    public static string? PeekFirstNonEmptyRecordText(string text)
    {
        var record = new StringBuilder();
        var inQuotes = false;
        var atFieldStart = true;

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

                    continue;
                }

                var candidate = record.ToString();
                record.Clear();
                atFieldStart = true;
                if (ch == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                if (!string.IsNullOrWhiteSpace(candidate))
                {
                    return candidate;
                }

                continue;
            }

            if (inQuotes)
            {
                record.Append(ch);
                if (ch == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        record.Append(text[index + 1]);
                        index++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }

                continue;
            }

            if (ch == '"' && atFieldStart)
            {
                inQuotes = true;
                atFieldStart = false;
                record.Append(ch);
                continue;
            }

            if (ch is ',' or '\t' or '|' or ';')
            {
                atFieldStart = true;
            }
            else if (!char.IsWhiteSpace(ch))
            {
                atFieldStart = false;
            }

            record.Append(ch);
        }

        var tail = record.ToString();
        return string.IsNullOrWhiteSpace(tail) ? null : tail;
    }

    public static List<ParsedCsvRecord> ParseRecords(string text, char delimiter)
    {
        var records = new List<ParsedCsvRecord>();
        var currentCells = new List<string>();
        var currentCell = new StringBuilder();
        var rawRecord = new StringBuilder();
        var state = CellParseState.BeforeCell;
        var currentLine = 1;
        var recordStartLine = 1;

        for (var index = 0; index < text.Length; index++)
        {
            var ch = text[index];

            if (state == CellParseState.InQuotedCell)
            {
                if (ch == '"')
                {
                    rawRecord.Append(ch);
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        rawRecord.Append(text[index + 1]);
                        currentCell.Append('"');
                        index++;
                    }
                    else
                    {
                        state = CellParseState.AfterClosingQuote;
                    }

                    continue;
                }

                if (ch == '\r' || ch == '\n')
                {
                    rawRecord.Append(ch);
                    currentCell.Append(ch);
                    if (ch == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        rawRecord.Append(text[index + 1]);
                        currentCell.Append(text[index + 1]);
                        index++;
                    }

                    currentLine++;
                    continue;
                }

                rawRecord.Append(ch);
                currentCell.Append(ch);
                continue;
            }

            if (ch == '\r' || ch == '\n')
            {
                FinishCurrentCell(currentCells, currentCell, state);
                EmitRecordIfNonEmpty(records, currentCells, rawRecord, recordStartLine);

                currentCells.Clear();
                currentCell.Clear();
                rawRecord.Clear();
                state = CellParseState.BeforeCell;

                if (ch == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                currentLine++;
                recordStartLine = currentLine;
                continue;
            }

            rawRecord.Append(ch);

            if (ch == delimiter)
            {
                FinishCurrentCell(currentCells, currentCell, state);
                currentCell.Clear();
                state = CellParseState.BeforeCell;
                continue;
            }

            switch (state)
            {
                case CellParseState.BeforeCell:
                    if (ch == '"')
                    {
                        state = CellParseState.InQuotedCell;
                    }
                    else if (!char.IsWhiteSpace(ch))
                    {
                        state = CellParseState.InUnquotedCell;
                        currentCell.Append(ch);
                    }
                    break;

                case CellParseState.InUnquotedCell:
                    currentCell.Append(ch);
                    break;

                case CellParseState.AfterClosingQuote:
                    if (!char.IsWhiteSpace(ch))
                    {
                        throw new InvalidOperationException($"CSV format error at line {currentLine}: Unexpected character after closing quote.");
                    }
                    break;
            }
        }

        if (state == CellParseState.InQuotedCell)
        {
            throw new InvalidOperationException($"CSV format error at line {recordStartLine}: Quoted field was not closed.");
        }

        if (rawRecord.Length > 0)
        {
            FinishCurrentCell(currentCells, currentCell, state);
            EmitRecordIfNonEmpty(records, currentCells, rawRecord, recordStartLine);
        }

        return records;
    }

    public static string[] ParseRecord(string record, char delimiter, int physicalLineNumber = 1)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var state = CellParseState.BeforeCell;

        for (var index = 0; index < record.Length; index++)
        {
            var ch = record[index];

            if (state == CellParseState.InQuotedCell)
            {
                if (ch == '"')
                {
                    if (index + 1 < record.Length && record[index + 1] == '"')
                    {
                        cell.Append('"');
                        index++;
                    }
                    else
                    {
                        state = CellParseState.AfterClosingQuote;
                    }
                }
                else
                {
                    cell.Append(ch);
                }

                continue;
            }

            if (ch == delimiter)
            {
                FinishCurrentCell(cells, cell, state);
                cell.Clear();
                state = CellParseState.BeforeCell;
                continue;
            }

            switch (state)
            {
                case CellParseState.BeforeCell:
                    if (ch == '"')
                    {
                        state = CellParseState.InQuotedCell;
                    }
                    else if (!char.IsWhiteSpace(ch))
                    {
                        state = CellParseState.InUnquotedCell;
                        cell.Append(ch);
                    }
                    break;

                case CellParseState.InUnquotedCell:
                    cell.Append(ch);
                    break;

                case CellParseState.AfterClosingQuote:
                    if (!char.IsWhiteSpace(ch))
                    {
                        throw new InvalidOperationException($"CSV format error at line {physicalLineNumber}: Unexpected character after closing quote.");
                    }
                    break;
            }
        }

        if (state == CellParseState.InQuotedCell)
        {
            throw new InvalidOperationException($"CSV format error at line {physicalLineNumber}: Quoted field was not closed.");
        }

        FinishCurrentCell(cells, cell, state);
        return cells.ToArray();
    }

    private static void FinishCurrentCell(List<string> cells, StringBuilder currentCell, CellParseState state)
    {
        var value = state switch
        {
            CellParseState.InQuotedCell or CellParseState.AfterClosingQuote => currentCell.ToString(),
            CellParseState.InUnquotedCell => currentCell.ToString().Trim(),
            _ => string.Empty
        };
        cells.Add(value);
    }

    private static void EmitRecordIfNonEmpty(
        List<ParsedCsvRecord> records,
        List<string> currentCells,
        StringBuilder rawRecord,
        int startLine)
    {
        if (string.IsNullOrWhiteSpace(rawRecord.ToString()) &&
            currentCells.All(string.IsNullOrEmpty))
        {
            return;
        }

        records.Add(new ParsedCsvRecord(currentCells.ToArray(), startLine));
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
        var atFieldStart = true;

        for (var index = 0; index < record.Length; index++)
        {
            var ch = record[index];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (index + 1 < record.Length && record[index + 1] == '"')
                    {
                        index++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }

                continue;
            }

            if (ch == '"' && atFieldStart)
            {
                inQuotes = true;
                atFieldStart = false;
            }
            else if (ch == delimiter)
            {
                count++;
                atFieldStart = true;
            }
            else if (!char.IsWhiteSpace(ch))
            {
                atFieldStart = false;
            }
        }

        return count;
    }
}

internal sealed record ParsedCsvRecord(string[] Cells, int StartLine);
