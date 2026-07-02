using System.Security.Cryptography;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

internal sealed class TemplateFileNamePolicy
{
    public string GetStorageName(string templateName)
    {
        var safeName = GetLegacyName(templateName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "template";
        }

        var hash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(templateName.Trim())))[..12];
        return $"{safeName}_{hash}";
    }

    public string GetLegacyName(string templateName)
    {
        return FileNameUtil.Sanitize(templateName);
    }
}
