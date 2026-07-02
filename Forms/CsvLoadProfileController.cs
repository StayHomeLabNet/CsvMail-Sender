using CsvMailSender.Models;
using CsvMailSender.Services;

namespace CsvMailSender.Forms;

internal sealed class CsvLoadProfileController
{
    private readonly Form _owner;
    private readonly SettingsStore _settingsStore;
    private readonly Func<AppSettings> _getSettings;
    private readonly ComboBox _profileComboBox;
    private readonly TextBox _csvPathTextBox;
    private readonly ComboBox _delimiterComboBox;
    private readonly ComboBox _emailColumnComboBox;
    private readonly CheckBox _watchFolderCheckBox;
    private readonly NumericUpDown _sendIntervalControl;
    private readonly NumericUpDown _maxPerMinuteControl;
    private readonly NumericUpDown _sameDomainWaitControl;
    private readonly Func<string> _getCurrentTemplateName;
    private readonly Action _saveTemplateDraftIfNeeded;
    private readonly Action<string> _selectTemplateByName;
    private readonly Action<string> _tryLoadCsv;
    private readonly Action _updateCsvFolderWatcher;

    public CsvLoadProfileController(
        Form owner,
        SettingsStore settingsStore,
        Func<AppSettings> getSettings,
        ComboBox profileComboBox,
        TextBox csvPathTextBox,
        ComboBox delimiterComboBox,
        ComboBox emailColumnComboBox,
        CheckBox watchFolderCheckBox,
        NumericUpDown sendIntervalControl,
        NumericUpDown maxPerMinuteControl,
        NumericUpDown sameDomainWaitControl,
        Func<string> getCurrentTemplateName,
        Action saveTemplateDraftIfNeeded,
        Action<string> selectTemplateByName,
        Action<string> tryLoadCsv,
        Action updateCsvFolderWatcher)
    {
        _owner = owner;
        _settingsStore = settingsStore;
        _getSettings = getSettings;
        _profileComboBox = profileComboBox;
        _csvPathTextBox = csvPathTextBox;
        _delimiterComboBox = delimiterComboBox;
        _emailColumnComboBox = emailColumnComboBox;
        _watchFolderCheckBox = watchFolderCheckBox;
        _sendIntervalControl = sendIntervalControl;
        _maxPerMinuteControl = maxPerMinuteControl;
        _sameDomainWaitControl = sameDomainWaitControl;
        _getCurrentTemplateName = getCurrentTemplateName;
        _saveTemplateDraftIfNeeded = saveTemplateDraftIfNeeded;
        _selectTemplateByName = selectTemplateByName;
        _tryLoadCsv = tryLoadCsv;
        _updateCsvFolderWatcher = updateCsvFolderWatcher;
    }

    public bool IsApplyingProfile { get; private set; }
    public bool IsRefreshingProfiles { get; private set; }

    public void Refresh()
    {
        var settings = _getSettings();
        IsRefreshingProfiles = true;
        try
        {
            settings.CsvLoadProfiles ??= [];
            _profileComboBox.DataSource = null;
            _profileComboBox.DataSource = settings.CsvLoadProfiles
                .OrderBy(profile => profile.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            _profileComboBox.DisplayMember = nameof(CsvLoadProfile.Name);

            if (!string.IsNullOrWhiteSpace(settings.SelectedCsvLoadProfileName))
            {
                SelectByName(settings.SelectedCsvLoadProfileName);
            }
        }
        finally
        {
            IsRefreshingProfiles = false;
        }
    }

    public void Save()
    {
        var initialName = _profileComboBox.SelectedItem is CsvLoadProfile selected
            ? selected.Name
            : BuildDefaultName();

        using var form = new CsvLoadProfileNameForm(initialName);
        if (form.ShowDialog(_owner) != DialogResult.OK)
        {
            return;
        }

        var settings = _getSettings();
        settings.CsvLoadProfiles ??= [];
        var profile = BuildProfile(form.ProfileName);
        var existing = settings.CsvLoadProfiles.FirstOrDefault(item =>
            string.Equals(item.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            settings.CsvLoadProfiles.Add(profile);
        }
        else
        {
            existing.CsvPath = profile.CsvPath;
            existing.DelimiterMode = profile.DelimiterMode;
            existing.EmailColumnName = profile.EmailColumnName;
            existing.TemplateName = profile.TemplateName;
            existing.WatchFolder = profile.WatchFolder;
            existing.SendIntervalSeconds = profile.SendIntervalSeconds;
            existing.MaxPerMinute = profile.MaxPerMinute;
            existing.SameDomainWaitSeconds = profile.SameDomainWaitSeconds;
        }

        settings.SelectedCsvLoadProfileName = profile.Name;
        ApplyProfileToSettings(settings, profile);
        _settingsStore.Save(settings);
        Refresh();
        SelectByName(profile.Name);
    }

    public void DeleteSelected()
    {
        if (_profileComboBox.SelectedItem is not CsvLoadProfile profile)
        {
            MessageBox.Show(_owner, LocalizationService.T("Please select a CSV load profile first."), LocalizationService.T("CSV Load Profile"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show(_owner, string.Format(LocalizationService.T("Delete CSV load profile '{0}'?"), profile.Name), LocalizationService.T("CSV Load Profile"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        var settings = _getSettings();
        settings.CsvLoadProfiles.RemoveAll(item => string.Equals(item.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
        if (string.Equals(settings.SelectedCsvLoadProfileName, profile.Name, StringComparison.OrdinalIgnoreCase))
        {
            settings.SelectedCsvLoadProfileName = string.Empty;
        }

        _settingsStore.Save(settings);
        Refresh();
    }

    public void ApplySelected()
    {
        if (IsRefreshingProfiles || _profileComboBox.SelectedItem is not CsvLoadProfile profile)
        {
            return;
        }

        var settings = _getSettings();
        try
        {
            IsApplyingProfile = true;
            _saveTemplateDraftIfNeeded();
            settings.SelectedCsvLoadProfileName = profile.Name;
            ApplyProfileToSettings(settings, profile);
            _settingsStore.Save(settings);

            _csvPathTextBox.Text = profile.CsvPath;
            _delimiterComboBox.SelectedItem = profile.DelimiterMode;
            SetNumericValue(_sendIntervalControl, profile.SendIntervalSeconds);
            SetNumericValue(_maxPerMinuteControl, profile.MaxPerMinute);
            SetNumericValue(_sameDomainWaitControl, profile.SameDomainWaitSeconds);
            if (!string.IsNullOrWhiteSpace(profile.TemplateName))
            {
                _selectTemplateByName(profile.TemplateName);
            }

            if (!string.IsNullOrWhiteSpace(profile.CsvPath))
            {
                _tryLoadCsv(profile.CsvPath);
            }

            SelectEmailColumn(profile.EmailColumnName);
            _watchFolderCheckBox.Checked = profile.WatchFolder && Directory.Exists(profile.CsvPath);
            _updateCsvFolderWatcher();
        }
        finally
        {
            IsApplyingProfile = false;
        }
    }

    public void SelectMatching()
    {
        var settings = _getSettings();
        if (IsApplyingProfile || settings.CsvLoadProfiles.Count == 0)
        {
            return;
        }

        var path = _csvPathTextBox.Text.Trim();
        var delimiterMode = (CsvDelimiterMode)(_delimiterComboBox.SelectedItem ?? CsvDelimiterMode.Auto);
        var sendIntervalSeconds = (int)_sendIntervalControl.Value;
        var maxPerMinute = (int)_maxPerMinuteControl.Value;
        var sameDomainWaitSeconds = (int)_sameDomainWaitControl.Value;
        var profile = settings.CsvLoadProfiles.FirstOrDefault(item =>
            string.Equals(item.CsvPath, path, StringComparison.OrdinalIgnoreCase) &&
            item.DelimiterMode == delimiterMode &&
            item.SendIntervalSeconds == sendIntervalSeconds &&
            item.MaxPerMinute == maxPerMinute &&
            item.SameDomainWaitSeconds == sameDomainWaitSeconds);
        if (profile is null)
        {
            return;
        }

        settings.SelectedCsvLoadProfileName = profile.Name;
        try
        {
            IsRefreshingProfiles = true;
            SelectByName(profile.Name);
        }
        finally
        {
            IsRefreshingProfiles = false;
        }
    }

    public void SelectByName(string profileName)
    {
        foreach (var item in _profileComboBox.Items)
        {
            if (item is CsvLoadProfile profile && string.Equals(profile.Name, profileName, StringComparison.OrdinalIgnoreCase))
            {
                _profileComboBox.SelectedItem = item;
                return;
            }
        }
    }

    private CsvLoadProfile BuildProfile(string profileName)
    {
        return new CsvLoadProfile
        {
            Name = profileName.Trim(),
            CsvPath = _csvPathTextBox.Text.Trim(),
            DelimiterMode = (CsvDelimiterMode)(_delimiterComboBox.SelectedItem ?? CsvDelimiterMode.Auto),
            EmailColumnName = Convert.ToString(_emailColumnComboBox.SelectedItem) ?? string.Empty,
            TemplateName = _getCurrentTemplateName(),
            WatchFolder = _watchFolderCheckBox.Checked,
            SendIntervalSeconds = (int)_sendIntervalControl.Value,
            MaxPerMinute = (int)_maxPerMinuteControl.Value,
            SameDomainWaitSeconds = (int)_sameDomainWaitControl.Value
        };
    }

    private static void ApplyProfileToSettings(AppSettings settings, CsvLoadProfile profile)
    {
        settings.LastCsvPath = profile.CsvPath;
        settings.DelimiterMode = profile.DelimiterMode;
        settings.EmailColumnName = profile.EmailColumnName;
        settings.SendRate ??= new SendRateOptions();
        settings.SendIntervalSeconds = Math.Max(1, profile.SendIntervalSeconds);
        settings.SendRate.MaxPerMinute = Math.Max(0, profile.MaxPerMinute);
        settings.SendRate.SameDomainWaitSeconds = Math.Max(0, profile.SameDomainWaitSeconds);
        if (!string.IsNullOrWhiteSpace(profile.TemplateName))
        {
            settings.LastTemplateName = profile.TemplateName;
        }
    }

    private static void SetNumericValue(NumericUpDown control, int value)
    {
        control.Value = Math.Max(control.Minimum, Math.Min(control.Maximum, Convert.ToDecimal(value)));
    }

    private string BuildDefaultName()
    {
        var settings = _getSettings();
        var path = _csvPathTextBox.Text.Trim();
        var baseName = Directory.Exists(path)
            ? new DirectoryInfo(path).Name
            : Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrWhiteSpace(baseName))
        {
            baseName = "CSV Profile";
        }

        var candidate = baseName;
        var suffix = 2;
        while (settings.CsvLoadProfiles.Any(profile => string.Equals(profile.Name, candidate, StringComparison.OrdinalIgnoreCase)))
        {
            candidate = $"{baseName} {suffix}";
            suffix++;
        }

        return candidate;
    }

    private void SelectEmailColumn(string emailColumnName)
    {
        if (string.IsNullOrWhiteSpace(emailColumnName))
        {
            return;
        }

        var match = _emailColumnComboBox.Items
            .Cast<string>()
            .FirstOrDefault(item => string.Equals(item, emailColumnName, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            _emailColumnComboBox.SelectedItem = match;
        }
    }
}
