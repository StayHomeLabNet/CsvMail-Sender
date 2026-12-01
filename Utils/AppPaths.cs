namespace CsvMailSender.Utils;

public static class AppPaths
{
    public static string AppDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CsvMailSender");

    public static string TemplatesDirectory => Path.Combine(AppDataDirectory, "templates");

    public static string TemplateBackupsDirectory => Path.Combine(AppDataDirectory, "template_backups");

    public static string LogsDirectory => Path.Combine(AppDataDirectory, "logs");

    public static string UpdatesDirectory => Path.Combine(AppDataDirectory, "updates");

    public static string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
}
