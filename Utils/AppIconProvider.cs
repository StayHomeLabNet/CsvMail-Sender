namespace CsvMailSender.Utils;

public static class AppIconProvider
{
    private const string IconRelativePath = "Assets\\CsvMailSender.ico";

    public static Icon? LoadIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, IconRelativePath);
        if (File.Exists(iconPath))
        {
            return new Icon(iconPath);
        }

        return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }
}
