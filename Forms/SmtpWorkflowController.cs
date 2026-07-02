using CsvMailSender.Models;
using CsvMailSender.Services;

namespace CsvMailSender.Forms;

internal sealed class SmtpWorkflowController
{
    private readonly Form _owner;
    private readonly SmtpMailSender _smtpMailSender = new();
    private readonly Func<AppSettings> _getSettings;
    private readonly Func<SmtpSettings> _getCurrentSmtpSettings;
    private readonly Action _saveSettings;

    public SmtpWorkflowController(
        Form owner,
        Func<AppSettings> getSettings,
        Func<SmtpSettings> getCurrentSmtpSettings,
        Action saveSettings)
    {
        _owner = owner;
        _getSettings = getSettings;
        _getCurrentSmtpSettings = getCurrentSmtpSettings;
        _saveSettings = saveSettings;
    }

    public void OpenSmtpSettings()
    {
        var settings = _getSettings();
        SmtpProfileSettingsService.EnsureInitialized(settings);
        using var form = new SmtpSettingsForm(settings.SmtpProfiles, settings.SelectedSmtpProfileName);
        if (form.ShowDialog(_owner) != DialogResult.OK)
        {
            return;
        }

        settings.Smtp = form.ResultSettings;
        settings.SmtpProfiles = form.ResultProfiles.ToList();
        settings.SelectedSmtpProfileName = form.ResultSelectedProfileName;
        _saveSettings();
    }

    public void OpenSendHistory()
    {
        var settings = _getSettings();
        _saveSettings();
        using var form = new SendHistoryForm(_getCurrentSmtpSettings(), settings.SendIntervalSeconds, settings.SendRate, settings.SendErrorMode, settings.SendLog);
        form.ShowDialog(_owner);
    }

    public async Task TestSendAsync()
    {
        try
        {
            _saveSettings();
            var smtpSettings = _getCurrentSmtpSettings();
            var target = ResolveTestRecipient(smtpSettings);
            await _smtpMailSender.SendTestMailAsync(smtpSettings, target, CancellationToken.None);
            MessageBox.Show(_owner, string.Format(LocalizationService.T("Test mail sent to: {0}"), target));
        }
        catch (Exception ex)
        {
            MessageBox.Show(_owner, ex.Message, LocalizationService.T("Test Send Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string ResolveTestRecipient(SmtpSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.TestToAddress))
        {
            return settings.TestToAddress.Trim();
        }

        if (!string.IsNullOrWhiteSpace(settings.FromAddress))
        {
            return settings.FromAddress.Trim();
        }

        throw new InvalidOperationException("Please set Test To or From Address before sending a test email.");
    }
}
