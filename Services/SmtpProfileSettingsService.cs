using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal static class SmtpProfileSettingsService
{
    public static void EnsureInitialized(AppSettings settings)
    {
        settings.SmtpProfiles ??= [];

        if (settings.SmtpProfiles.Count == 0)
        {
            settings.SmtpProfiles.Add(new SmtpProfile
            {
                Name = "Default",
                Settings = Clone(settings.Smtp)
            });
        }

        if (string.IsNullOrWhiteSpace(settings.SelectedSmtpProfileName) ||
            !settings.SmtpProfiles.Any(profile => string.Equals(profile.Name, settings.SelectedSmtpProfileName, StringComparison.OrdinalIgnoreCase)))
        {
            settings.SelectedSmtpProfileName = settings.SmtpProfiles[0].Name;
        }

        settings.Smtp = Clone(GetCurrent(settings));
    }

    public static SmtpSettings GetCurrent(AppSettings settings)
    {
        var selectedName = settings.SelectedSmtpProfileName;
        var profile = settings.SmtpProfiles.FirstOrDefault(item =>
            string.Equals(item.Name, selectedName, StringComparison.OrdinalIgnoreCase));
        return Clone(profile?.Settings ?? settings.Smtp);
    }

    public static SmtpSettings Clone(SmtpSettings settings)
    {
        return new SmtpSettings
        {
            Host = settings.Host,
            Port = settings.Port,
            EncryptionMode = settings.EncryptionMode,
            AllowInvalidServerCertificate = settings.AllowInvalidServerCertificate,
            UseAuthentication = settings.UseAuthentication,
            UserName = settings.UserName,
            PasswordEncrypted = settings.PasswordEncrypted,
            FromAddress = settings.FromAddress,
            FromName = settings.FromName,
            TestToAddress = settings.TestToAddress
        };
    }
}
