using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class SmtpProfileEditorService
{
    private readonly List<SmtpProfile> _profiles;

    public SmtpProfileEditorService(IReadOnlyList<SmtpProfile> profiles)
    {
        _profiles = profiles.Select(CloneProfile).ToList();
        if (_profiles.Count == 0)
        {
            _profiles.Add(new SmtpProfile
            {
                Name = "Default",
                Settings = new SmtpSettings()
            });
        }
    }

    public IReadOnlyList<SmtpProfile> Profiles => _profiles;

    public IReadOnlyList<string> ProfileNames => _profiles.Select(profile => profile.Name).ToList();

    public bool CanDelete => _profiles.Count > 1;

    public SmtpProfile? FindByName(string profileName)
    {
        return _profiles.FirstOrDefault(profile => string.Equals(profile.Name, profileName, StringComparison.OrdinalIgnoreCase));
    }

    public void SaveSettings(string profileName, SmtpSettings settings)
    {
        if (string.IsNullOrWhiteSpace(profileName))
        {
            return;
        }

        var profile = FindByName(profileName);
        if (profile is not null)
        {
            profile.Settings = settings;
        }
    }

    public SmtpProfile CreateNewProfile()
    {
        var profile = new SmtpProfile
        {
            Name = GenerateUniqueProfileName("Profile"),
            Settings = new SmtpSettings()
        };
        _profiles.Add(profile);
        return profile;
    }

    public SmtpProfile? DuplicateProfile(string profileName)
    {
        var profile = FindByName(profileName);
        if (profile is null)
        {
            return null;
        }

        var duplicate = CloneProfile(profile);
        duplicate.Name = GenerateUniqueProfileName($"{profile.Name} Copy");
        _profiles.Add(duplicate);
        return duplicate;
    }

    public SmtpProfile? DeleteProfile(string profileName)
    {
        var profile = FindByName(profileName);
        if (profile is null || _profiles.Count == 1)
        {
            return profile;
        }

        _profiles.Remove(profile);
        return _profiles[0];
    }

    public IReadOnlyList<SmtpProfile> CloneProfiles()
    {
        return _profiles.Select(CloneProfile).ToList();
    }

    private string GenerateUniqueProfileName(string baseName)
    {
        var candidate = baseName;
        var suffix = 2;
        while (_profiles.Any(profile => string.Equals(profile.Name, candidate, StringComparison.OrdinalIgnoreCase)))
        {
            candidate = $"{baseName} {suffix}";
            suffix++;
        }

        return candidate;
    }

    private static SmtpProfile CloneProfile(SmtpProfile profile)
    {
        return new SmtpProfile
        {
            Name = profile.Name,
            Settings = new SmtpSettings
            {
                Host = profile.Settings.Host,
                Port = profile.Settings.Port,
                EncryptionMode = profile.Settings.EncryptionMode,
                AllowInvalidServerCertificate = profile.Settings.AllowInvalidServerCertificate,
                UseAuthentication = profile.Settings.UseAuthentication,
                UserName = profile.Settings.UserName,
                PasswordEncrypted = profile.Settings.PasswordEncrypted,
                FromAddress = profile.Settings.FromAddress,
                FromName = profile.Settings.FromName,
                TestToAddress = profile.Settings.TestToAddress
            }
        };
    }
}
