using CsvMailSender.Controls;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class SmtpSettingsForm : Form
{
    private readonly FixedHeightComboBox _cmbProfiles = new() { Width = 260 };
    private readonly Button _btnNewProfile = new() { Text = "New" };
    private readonly Button _btnDuplicateProfile = new() { Text = "Duplicate" };
    private readonly Button _btnDeleteProfile = new() { Text = "Delete" };
    private readonly TextBox _txtHost = new() { Width = 260 };
    private readonly FixedHeightNumericUpDown _numPort = new() { Minimum = 1, Maximum = 65535, Value = 587 };
    private readonly FixedHeightComboBox _cmbEncryption = new() { Width = 160 };
    private readonly CheckBox _chkAllowInvalidCertificate = new()
    {
        Text = "Allow invalid server certificate",
        AutoSize = true
    };
    private readonly Label _lblInvalidCertificateWarning = new()
    {
        AutoSize = true,
        ForeColor = UiStyle.Error,
        MaximumSize = new Size(520, 0),
        Text = "Warning: this disables SMTP server certificate validation and can allow interception or impersonation.",
        Visible = false
    };
    private readonly CheckBox _chkUseAuthentication = new()
    {
        Text = "Use Authentication",
        AutoSize = true,
        Checked = true
    };
    private readonly TextBox _txtUser = new() { Width = 260 };
    private readonly TextBox _txtPassword = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly CheckBox _chkShowPassword = new() { Text = "Show Password" };
    private readonly TextBox _txtFromAddress = new() { Width = 260 };
    private readonly TextBox _txtFromName = new() { Width = 260 };
    private readonly TextBox _txtTestToAddress = new() { Width = 260 };
    private readonly SmtpMailSender _smtpMailSender = new();
    private readonly Label _lblPasswordNotice = new() { AutoSize = true, ForeColor = UiStyle.Warning };
    private readonly SmtpProfileEditorService _profileEditor;
    private readonly SmtpSettingsEditorAdapter _settingsEditor;
    private string _activeProfileName = string.Empty;
    private bool _isLoadingProfile;

    public SmtpSettingsForm(IReadOnlyList<SmtpProfile> profiles, string selectedProfileName)
    {
        _profileEditor = new SmtpProfileEditorService(profiles);
        _settingsEditor = new SmtpSettingsEditorAdapter(
            _txtHost,
            _numPort,
            _cmbEncryption,
            _chkAllowInvalidCertificate,
            _chkUseAuthentication,
            _txtUser,
            _txtPassword,
            _txtFromAddress,
            _txtFromName,
            _txtTestToAddress,
            _lblPasswordNotice);

        Text = "SMTP Settings";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 560);
        MinimumSize = new Size(640, 560);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;

        _cmbEncryption.DataSource = Enum.GetValues<SmtpEncryptionMode>()
            .Select(mode => new SmtpEncryptionModeComboBoxItem(mode))
            .ToList();
        _cmbEncryption.DisplayMember = nameof(SmtpEncryptionModeComboBoxItem.DisplayText);
        _cmbEncryption.ValueMember = nameof(SmtpEncryptionModeComboBoxItem.Value);
        UiStyle.ApplyComboBoxStyle(_cmbProfiles, _cmbEncryption);
        UiStyle.ApplyNumericStyle(_numPort);

        _chkShowPassword.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;
        _chkUseAuthentication.CheckedChanged += (_, _) => UpdateAuthenticationControlState();
        _chkAllowInvalidCertificate.CheckedChanged += (_, _) => HandleAllowInvalidCertificateChanged();
        _cmbProfiles.SelectedIndexChanged += (_, _) => HandleProfileSelectionChanged();
        _btnNewProfile.Click += (_, _) => CreateNewProfile();
        _btnDuplicateProfile.Click += (_, _) => DuplicateSelectedProfile();
        _btnDeleteProfile.Click += (_, _) => DeleteSelectedProfile();

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 15,
            Padding = new Padding(12, 12, 12, 10)
        };

        var profilePanel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0)
        };
        UiStyle.ApplyButtonStyle(_btnNewProfile, _btnDuplicateProfile, _btnDeleteProfile);
        profilePanel.Controls.Add(_cmbProfiles);
        profilePanel.Controls.Add(_btnNewProfile);
        profilePanel.Controls.Add(_btnDuplicateProfile);
        profilePanel.Controls.Add(_btnDeleteProfile);

        AddRow(table, 0, "Profile", profilePanel);
        AddRow(table, 1, "Host", _txtHost);
        AddRow(table, 2, "Port", _numPort);
        AddRow(table, 3, "Encryption", _cmbEncryption);
        table.Controls.Add(_chkAllowInvalidCertificate, 1, 4);
        table.Controls.Add(_lblInvalidCertificateWarning, 1, 5);
        table.Controls.Add(_chkUseAuthentication, 1, 6);
        AddRow(table, 7, "User", _txtUser);
        AddRow(table, 8, "Password", _txtPassword);
        table.Controls.Add(_chkShowPassword, 1, 9);
        table.Controls.Add(_lblPasswordNotice, 1, 10);
        AddRow(table, 11, "From Address", _txtFromAddress);
        AddRow(table, 12, "From Name", _txtFromName);
        AddRow(table, 13, "Test To", _txtTestToAddress);

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var btnSave = new Button { Text = "Save" };
        var btnTestSend = new Button { Text = "Test Send" };
        UiStyle.ApplyButtonStyle(btnCancel, btnSave, btnTestSend);

        btnSave.Click += (_, _) => SaveAndClose();
        btnTestSend.Click += async (_, _) => await TestSendAsync();

        buttons.Controls.Add(btnCancel);
        buttons.Controls.Add(btnSave);
        buttons.Controls.Add(btnTestSend);
        table.Controls.Add(buttons, 1, 14);

        Controls.Add(table);
        UiStyle.ApplyFormTheme(this);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        LoadProfileChoices(selectedProfileName);
        UpdateAuthenticationControlState();
        UpdateInvalidCertificateWarning();
    }

    public SmtpSettings ResultSettings { get; private set; } = new();
    public IReadOnlyList<SmtpProfile> ResultProfiles { get; private set; } = [];
    public string ResultSelectedProfileName { get; private set; } = string.Empty;

    private static void AddRow(TableLayoutPanel table, int row, string labelText, Control control)
    {
        table.Controls.Add(new Label { Text = labelText, AutoSize = true }, 0, row);
        table.Controls.Add(control, 1, row);
    }

    private void SaveAndClose()
    {
        SaveEditorIntoSelectedProfile();
        ResultProfiles = _profileEditor.CloneProfiles();
        ResultSelectedProfileName = GetSelectedProfileName();
        ResultSettings = _profileEditor.FindByName(ResultSelectedProfileName)?.Settings ?? new SmtpSettings();
        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task TestSendAsync()
    {
        try
        {
            var settings = _settingsEditor.BuildSettings();
            UseWaitCursor = true;
            var target = ResolveTestRecipient(settings);

            await _smtpMailSender.SendTestMailAsync(settings, target, CancellationToken.None);
            MessageBox.Show(string.Format(LocalizationService.T("Test mail sent to: {0}"), target));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.T("SMTP Test Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private static string ResolveTestRecipient(SmtpSettings settings)
    {
        if (EmailValidator.IsValid(settings.TestToAddress))
        {
            return settings.TestToAddress;
        }

        if (EmailValidator.IsValid(settings.FromAddress))
        {
            return settings.FromAddress;
        }

        throw new InvalidOperationException(LocalizationService.T("Set Test To or From Address before sending a test email."));
    }

    private void LoadProfileChoices(string selectedProfileName)
    {
        _isLoadingProfile = true;
        _cmbProfiles.DataSource = null;
        _cmbProfiles.DataSource = _profileEditor.ProfileNames;
        if (_cmbProfiles.Items.Count == 0)
        {
            _isLoadingProfile = false;
            return;
        }

        var selected = _profileEditor.FindByName(selectedProfileName);
        _cmbProfiles.SelectedItem = selected?.Name ?? _profileEditor.Profiles[0].Name;
        _activeProfileName = GetSelectedProfileName();
        _isLoadingProfile = false;
        LoadSelectedProfileIntoEditor();
        UpdateDeleteButtonState();
    }

    private void HandleProfileSelectionChanged()
    {
        if (_isLoadingProfile)
        {
            return;
        }

        SaveEditorIntoProfile(_activeProfileName);
        _activeProfileName = GetSelectedProfileName();
        LoadSelectedProfileIntoEditor();
    }

    private void LoadSelectedProfileIntoEditor()
    {
        if (_isLoadingProfile)
        {
            return;
        }

        var profile = GetSelectedProfile();
        if (profile is null)
        {
            return;
        }

        _isLoadingProfile = true;
        try
        {
            _settingsEditor.ApplySettings(profile.Settings);
            UpdateAuthenticationControlState();
        }
        finally
        {
            _isLoadingProfile = false;
        }
    }

    private void SaveEditorIntoSelectedProfile()
    {
        SaveEditorIntoProfile(GetSelectedProfileName());
    }

    private void SaveEditorIntoProfile(string profileName)
    {
        if (string.IsNullOrWhiteSpace(profileName))
        {
            return;
        }

        _profileEditor.SaveSettings(profileName, _settingsEditor.BuildSettings());
    }

    private void CreateNewProfile()
    {
        SaveEditorIntoSelectedProfile();
        var profile = _profileEditor.CreateNewProfile();
        _activeProfileName = profile.Name;
        LoadProfileChoices(profile.Name);
    }

    private void DuplicateSelectedProfile()
    {
        var profile = GetSelectedProfile();
        if (profile is null)
        {
            return;
        }

        SaveEditorIntoSelectedProfile();
        var duplicate = _profileEditor.DuplicateProfile(profile.Name);
        if (duplicate is null)
        {
            return;
        }

        _activeProfileName = duplicate.Name;
        LoadProfileChoices(duplicate.Name);
    }

    private void DeleteSelectedProfile()
    {
        var profile = GetSelectedProfile();
        if (profile is null)
        {
            return;
        }

        if (!_profileEditor.CanDelete)
        {
            MessageBox.Show(LocalizationService.T("At least one SMTP profile is required."), LocalizationService.T("SMTP Profiles"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show(
                string.Format(LocalizationService.T("Delete SMTP profile '{0}'?"), profile.Name),
                LocalizationService.T("SMTP Profiles"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        var nextProfile = _profileEditor.DeleteProfile(profile.Name);
        if (nextProfile is not null)
        {
            _activeProfileName = nextProfile.Name;
            LoadProfileChoices(nextProfile.Name);
        }
    }

    private void UpdateDeleteButtonState()
    {
        _btnDeleteProfile.Enabled = _profileEditor.CanDelete;
    }

    private string GetSelectedProfileName()
    {
        return Convert.ToString(_cmbProfiles.SelectedItem) ?? string.Empty;
    }

    private SmtpProfile? GetSelectedProfile()
    {
        var selectedName = GetSelectedProfileName();
        return _profileEditor.FindByName(selectedName);
    }

    private void UpdateAuthenticationControlState()
    {
        var enabled = _chkUseAuthentication.Checked;
        _txtUser.Enabled = enabled;
        _txtPassword.Enabled = enabled;
        _chkShowPassword.Enabled = enabled;
    }

    private void HandleAllowInvalidCertificateChanged()
    {
        if (_isLoadingProfile)
        {
            UpdateInvalidCertificateWarning();
            return;
        }

        if (_chkAllowInvalidCertificate.Checked)
        {
            var result = MessageBox.Show(
                LocalizationService.T("This setting disables SMTP server certificate validation.\n\nIt can allow interception or impersonation by a third party. Usually you should leave it off.\n\nEnable it anyway?"),
                LocalizationService.T("Unsafe SMTP Setting"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                _chkAllowInvalidCertificate.Checked = false;
            }
        }

        UpdateInvalidCertificateWarning();
    }

    private void UpdateInvalidCertificateWarning()
    {
        _lblInvalidCertificateWarning.Visible = _chkAllowInvalidCertificate.Checked;
    }
}

internal sealed class SmtpEncryptionModeComboBoxItem
{
    public SmtpEncryptionModeComboBoxItem(SmtpEncryptionMode value)
    {
        Value = value;
        DisplayText = value switch
        {
            SmtpEncryptionMode.SslTls => "SSL/TLS",
            SmtpEncryptionMode.StartTls => "STARTTLS",
            _ => value.ToString()
        };
    }

    public SmtpEncryptionMode Value { get; }

    public string DisplayText { get; }
}
