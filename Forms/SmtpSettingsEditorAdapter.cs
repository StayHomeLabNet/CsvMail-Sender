using CsvMailSender.Controls;
using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

internal sealed class SmtpSettingsEditorAdapter
{
    private readonly TextBox _txtHost;
    private readonly FixedHeightNumericUpDown _numPort;
    private readonly FixedHeightComboBox _cmbEncryption;
    private readonly CheckBox _chkAllowInvalidCertificate;
    private readonly CheckBox _chkUseAuthentication;
    private readonly TextBox _txtUser;
    private readonly TextBox _txtPassword;
    private readonly TextBox _txtFromAddress;
    private readonly TextBox _txtFromName;
    private readonly TextBox _txtTestToAddress;
    private readonly Label _lblPasswordNotice;

    public SmtpSettingsEditorAdapter(
        TextBox txtHost,
        FixedHeightNumericUpDown numPort,
        FixedHeightComboBox cmbEncryption,
        CheckBox chkAllowInvalidCertificate,
        CheckBox chkUseAuthentication,
        TextBox txtUser,
        TextBox txtPassword,
        TextBox txtFromAddress,
        TextBox txtFromName,
        TextBox txtTestToAddress,
        Label lblPasswordNotice)
    {
        _txtHost = txtHost;
        _numPort = numPort;
        _cmbEncryption = cmbEncryption;
        _chkAllowInvalidCertificate = chkAllowInvalidCertificate;
        _chkUseAuthentication = chkUseAuthentication;
        _txtUser = txtUser;
        _txtPassword = txtPassword;
        _txtFromAddress = txtFromAddress;
        _txtFromName = txtFromName;
        _txtTestToAddress = txtTestToAddress;
        _lblPasswordNotice = lblPasswordNotice;
    }

    public SmtpSettings BuildSettings()
    {
        var useAuthentication = _chkUseAuthentication.Checked;
        return new SmtpSettings
        {
            Host = _txtHost.Text.Trim(),
            Port = (int)_numPort.Value,
            EncryptionMode = _cmbEncryption.SelectedValue is SmtpEncryptionMode mode
                ? mode
                : _cmbEncryption.SelectedItem is SmtpEncryptionModeComboBoxItem item
                    ? item.Value
                    : SmtpEncryptionMode.StartTls,
            AllowInvalidServerCertificate = _chkAllowInvalidCertificate.Checked,
            UseAuthentication = useAuthentication,
            UserName = _txtUser.Text.Trim(),
            PasswordEncrypted = useAuthentication ? DpapiUtil.Protect(_txtPassword.Text) : string.Empty,
            FromAddress = _txtFromAddress.Text.Trim(),
            FromName = _txtFromName.Text.Trim(),
            TestToAddress = _txtTestToAddress.Text.Trim()
        };
    }

    public void ApplySettings(SmtpSettings settings)
    {
        _txtHost.Text = settings.Host;
        _numPort.Value = Math.Max(_numPort.Minimum, Math.Min(_numPort.Maximum, settings.Port));
        if (_cmbEncryption.Items.Count > 0)
        {
            _cmbEncryption.SelectedValue = settings.EncryptionMode;
        }

        _txtUser.Text = settings.UserName;
        _chkAllowInvalidCertificate.Checked = settings.AllowInvalidServerCertificate;
        _chkUseAuthentication.Checked = settings.UseAuthentication;
        if (!settings.UseAuthentication)
        {
            _txtPassword.Text = string.Empty;
            _lblPasswordNotice.Text = string.Empty;
        }
        else if (DpapiUtil.TryUnprotect(settings.PasswordEncrypted, out var plainPassword))
        {
            _txtPassword.Text = plainPassword;
            _lblPasswordNotice.Text = string.Empty;
        }
        else if (!string.IsNullOrWhiteSpace(settings.PasswordEncrypted))
        {
            _txtPassword.Text = string.Empty;
            _lblPasswordNotice.Text = LocalizationService.T("Saved password could not be restored. Please enter it again.");
        }
        else
        {
            _txtPassword.Text = string.Empty;
            _lblPasswordNotice.Text = string.Empty;
        }

        _txtFromAddress.Text = settings.FromAddress;
        _txtFromName.Text = settings.FromName;
        _txtTestToAddress.Text = settings.TestToAddress;
    }
}
