using System.Text.Json;
using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _appDataDirectory;
    private readonly string _settingsFilePath;

    public SettingsStore()
        : this(AppPaths.AppDataDirectory)
    {
    }

    public SettingsStore(string appDataDirectory)
    {
        _appDataDirectory = appDataDirectory;
        _settingsFilePath = Path.Combine(_appDataDirectory, "settings.json");
        Directory.CreateDirectory(_appDataDirectory);
    }

    public AppSettings Load()
    {
        if (!File.Exists(_settingsFilePath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(_settingsFilePath, System.Text.Encoding.UTF8);
            return Normalize(JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings());
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_appDataDirectory);
        AtomicFileWriter.WriteAllText(_settingsFilePath, JsonSerializer.Serialize(settings, JsonOptions), System.Text.Encoding.UTF8);
    }

    private static AppSettings Normalize(AppSettings settings)
    {
        settings.SendRate ??= new SendRateOptions();
        settings.SendLog ??= new SendLogOptions();
        settings.TemplateDrafts ??= [];
        settings.CsvLoadProfiles ??= [];
        settings.SmtpProfiles ??= [];
        settings.Smtp ??= new SmtpSettings();
        return settings;
    }
}
