namespace CsvMailSender.Utils;

public static class FileNameUtil
{
    public static string Sanitize(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var buffer = value.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray();
        return new string(buffer).Trim();
    }
}
