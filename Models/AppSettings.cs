namespace CsvMailSender.Models;

public sealed class AppSettings
{
    public string LastCsvPath { get; set; } = string.Empty;
    public string LastTemplateName { get; set; } = string.Empty;
    public string Language { get; set; } = "en";
    public UiMode UiMode { get; set; } = UiMode.Advanced;
    public CsvDelimiterMode DelimiterMode { get; set; } = CsvDelimiterMode.Auto;
    public string EmailColumnName { get; set; } = "\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9";
    public List<CsvLoadProfile> CsvLoadProfiles { get; set; } = [];
    public string SelectedCsvLoadProfileName { get; set; } = string.Empty;
    public int SendIntervalSeconds { get; set; } = 5;
    public SendRateOptions SendRate { get; set; } = new();
    public SendLogOptions SendLog { get; set; } = new();
    public SendErrorMode SendErrorMode { get; set; } = SendErrorMode.Stop;
    public string LastDraftSlotKey { get; set; } = string.Empty;
    public string DraftTemplateName { get; set; } = string.Empty;
    public string DraftTemplateSubject { get; set; } = string.Empty;
    public string DraftTemplateBody { get; set; } = string.Empty;
    public Dictionary<string, TemplateDraftState> TemplateDrafts { get; set; } = new();
    public List<SmtpProfile> SmtpProfiles { get; set; } = [];
    public string SelectedSmtpProfileName { get; set; } = string.Empty;
    public SmtpSettings Smtp { get; set; } = new();
    public bool CheckUpdatesOnStartup { get; set; } = true;
    public bool AutoUpdateEnabled { get; set; }
    public int UpdateCheckIntervalHours { get; set; } = 6;
    public string SkippedUpdateVersion { get; set; } = string.Empty;
    public long LastUpdateCheckUtcMs { get; set; }
}
