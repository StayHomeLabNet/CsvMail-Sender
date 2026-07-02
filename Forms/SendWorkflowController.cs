using CsvMailSender.Models;
using CsvMailSender.Services;

namespace CsvMailSender.Forms;

internal sealed class SendWorkflowController
{
    private readonly Form _owner;
    private readonly Func<bool> _ensureCsvLoaded;
    private readonly Func<List<GeneratedMail>> _buildGeneratedMails;
    private readonly Func<SmtpSettings> _getCurrentSmtpSettings;
    private readonly Action _saveSettings;
    private readonly Func<int> _getSendIntervalSeconds;
    private readonly Func<SendRateOptions> _getSendRateOptions;
    private readonly Func<SendErrorMode> _getSendErrorMode;
    private readonly Func<SendLogOptions> _getSendLogOptions;

    public SendWorkflowController(
        Form owner,
        Func<bool> ensureCsvLoaded,
        Func<List<GeneratedMail>> buildGeneratedMails,
        Func<SmtpSettings> getCurrentSmtpSettings,
        Action saveSettings,
        Func<int> getSendIntervalSeconds,
        Func<SendRateOptions> getSendRateOptions,
        Func<SendErrorMode> getSendErrorMode,
        Func<SendLogOptions> getSendLogOptions)
    {
        _owner = owner;
        _ensureCsvLoaded = ensureCsvLoaded;
        _buildGeneratedMails = buildGeneratedMails;
        _getCurrentSmtpSettings = getCurrentSmtpSettings;
        _saveSettings = saveSettings;
        _getSendIntervalSeconds = getSendIntervalSeconds;
        _getSendRateOptions = getSendRateOptions;
        _getSendErrorMode = getSendErrorMode;
        _getSendLogOptions = getSendLogOptions;
    }

    public void OpenMailPreview()
    {
        if (!_ensureCsvLoaded())
        {
            return;
        }

        try
        {
            var mails = _buildGeneratedMails();
            using var form = new MailPreviewForm(
                mails,
                _getCurrentSmtpSettings(),
                _getSendIntervalSeconds(),
                _getSendRateOptions());
            var result = form.ShowDialog(_owner);
            if (result != DialogResult.OK)
            {
                return;
            }

            var selectedMails = form.SelectedMails;
            if (selectedMails.Count == 0)
            {
                MessageBox.Show(_owner, LocalizationService.T("Please select at least one row to send."), LocalizationService.T("Start Send"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _saveSettings();
            if (form.ScheduleRequested)
            {
                using var waitForm = new ScheduledSendWaitForm(form.ScheduledStartAt);
                if (waitForm.ShowDialog(_owner) != DialogResult.OK)
                {
                    return;
                }
            }

            using var sendForm = new SendProgressForm(
                selectedMails,
                _getCurrentSmtpSettings(),
                form.CampaignInfo,
                _getSendIntervalSeconds(),
                _getSendRateOptions(),
                _getSendErrorMode(),
                _getSendLogOptions());
            sendForm.ShowDialog(_owner);
        }
        catch (Exception ex)
        {
            MessageBox.Show(_owner, ex.Message, LocalizationService.T("Preview Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OpenPreflightCheck()
    {
        if (!_ensureCsvLoaded())
        {
            return;
        }

        try
        {
            var mails = _buildGeneratedMails();
            using var form = new PreflightCheckForm(mails);
            form.ShowDialog(_owner);
        }
        catch (Exception ex)
        {
            MessageBox.Show(_owner, ex.Message, LocalizationService.T("Preflight Check Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
