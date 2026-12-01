namespace CsvMailSender.Utils;

public static class CsvExportUtil
{
    public static string EscapeCell(string? value)
    {
        var safe = value ?? string.Empty;
        if (NeedsFormulaNeutralization(safe))
        {
            safe = "'" + safe;
        }

        safe = safe.Replace("\"", "\"\"");
        return $"\"{safe}\"";
    }

    private static bool NeedsFormulaNeutralization(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n';
    }
}
