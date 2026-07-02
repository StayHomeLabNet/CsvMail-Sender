using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

internal sealed class SendLogRetentionService
{
    private readonly SendHistoryStore _historyStore;

    public SendLogRetentionService()
        : this(new SendHistoryStore(AppPaths.LogsDirectory))
    {
    }

    public SendLogRetentionService(SendHistoryStore historyStore)
    {
        _historyStore = historyStore;
    }

    public int DeleteOldLogsIfEnabled(SendLogOptions options, DateTime now)
    {
        if (!options.AutoDeleteOldLogs || options.RetentionDays <= 0)
        {
            return 0;
        }

        var cutoff = now.Date.AddDays(-options.RetentionDays);
        return _historyStore.DeleteOlderThan(cutoff);
    }
}
