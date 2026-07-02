namespace CsvMailSender.Models;

public sealed class SendCampaignInfo
{
    public string ProjectName { get; set; } = string.Empty;
    public string CampaignName { get; set; } = string.Empty;
    public string Memo { get; set; } = string.Empty;

    public bool IsEmpty =>
        string.IsNullOrWhiteSpace(ProjectName) &&
        string.IsNullOrWhiteSpace(CampaignName) &&
        string.IsNullOrWhiteSpace(Memo);
}
