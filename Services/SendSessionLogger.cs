using CsvMailSender.Models;

namespace CsvMailSender.Services;

internal sealed class SendSessionLogger
{
    private readonly SendLogWriter _logWriter;

    public SendSessionLogger(SendLogWriter logWriter)
    {
        _logWriter = logWriter;
    }

    public string StartSession()
    {
        var logFilePath = _logWriter.CreateLogFilePath();
        _logWriter.WriteHeader(logFilePath);
        return logFilePath;
    }

    public void Log(string logFilePath, GeneratedMail mail, SendCampaignInfo campaignInfo, MailSendStatus status, string error)
    {
        _logWriter.Append(logFilePath, new SendLogEntry
        {
            Timestamp = DateTime.Now,
            RowNumber = mail.RowNumber,
            ToAddress = mail.ToAddress,
            Subject = mail.Subject,
            CampaignInfo = CloneCampaignInfo(campaignInfo),
            Status = status,
            ErrorMessage = error
        }, mail);
    }

    private static SendCampaignInfo CloneCampaignInfo(SendCampaignInfo campaignInfo)
    {
        return new SendCampaignInfo
        {
            ProjectName = campaignInfo.ProjectName,
            CampaignName = campaignInfo.CampaignName,
            Memo = campaignInfo.Memo
        };
    }
}
