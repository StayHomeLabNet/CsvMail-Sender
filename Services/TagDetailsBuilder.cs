using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Services;

public sealed class TagDetailsBuilder
{
    private readonly TemplateRenderer _templateRenderer;

    public TagDetailsBuilder(TemplateRenderer templateRenderer)
    {
        _templateRenderer = templateRenderer;
    }

    public List<TagDetail> Build(
        CsvDataSet csvData,
        string filter,
        TagUsageSource usageSource)
    {
        var usageMap = BuildUsageMap(usageSource);
        return csvData.Headers
            .Where(header => string.IsNullOrWhiteSpace(filter) || header.Contains(filter, StringComparison.CurrentCultureIgnoreCase))
            .Select(header => BuildDetail(csvData, header, usageMap))
            .ToList();
    }

    private TagDetail BuildDetail(
        CsvDataSet csvData,
        string header,
        IReadOnlyDictionary<string, List<string>> usageMap)
    {
        var sampleValue = csvData.Rows
            .Select(row => row.Values.TryGetValue(header, out var value) ? value : string.Empty)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
            ?? string.Empty;
        var nonEmptyValues = csvData.Rows
            .Select(row => row.Values.TryGetValue(header, out var value) ? value : string.Empty)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
        var emptyCount = csvData.Rows.Count - nonEmptyValues.Length;
        var emptyRate = csvData.Rows.Count == 0
            ? "0%"
            : $"{Math.Round((double)emptyCount / csvData.Rows.Count * 100, 1):0.#}%";
        var emailRate = BuildEmailRate(nonEmptyValues);
        var duplicateCount = BuildDuplicateCount(nonEmptyValues);
        var attachmentExistsRate = BuildAttachmentExistsRate(nonEmptyValues);
        var usedIn = usageMap.TryGetValue(header, out var locations) && locations.Count > 0
            ? string.Join(", ", locations)
            : "Unused";

        return new TagDetail(
            header,
            string.IsNullOrWhiteSpace(sampleValue) ? "(empty)" : sampleValue,
            emptyRate,
            emailRate,
            duplicateCount,
            attachmentExistsRate,
            usedIn);
    }

    private Dictionary<string, List<string>> BuildUsageMap(TagUsageSource source)
    {
        var usageMap = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        AddTagUsage(usageMap, source.Subject, "Subject");
        AddTagUsage(usageMap, source.Body, "Body");
        AddTagUsage(usageMap, source.CcAddresses, "CC");
        AddTagUsage(usageMap, source.BccAddresses, "BCC");
        AddSelectedColumnUsage(usageMap, source.CcColumnName, "CC Column");
        AddSelectedColumnUsage(usageMap, source.BccColumnName, "BCC Column");
        AddSelectedColumnUsage(usageMap, source.AttachmentColumnName, "Attachment Column");
        return usageMap;
    }

    private void AddTagUsage(Dictionary<string, List<string>> usageMap, string text, string location)
    {
        foreach (var tag in _templateRenderer.ExtractTags(text))
        {
            AddLocation(usageMap, tag, location);
        }
    }

    private static void AddSelectedColumnUsage(Dictionary<string, List<string>> usageMap, string columnName, string location)
    {
        if (!string.IsNullOrWhiteSpace(columnName))
        {
            AddLocation(usageMap, columnName, location);
        }
    }

    private static void AddLocation(Dictionary<string, List<string>> usageMap, string tag, string location)
    {
        if (!usageMap.TryGetValue(tag, out var locations))
        {
            locations = [];
            usageMap[tag] = locations;
        }

        if (!locations.Contains(location, StringComparer.OrdinalIgnoreCase))
        {
            locations.Add(location);
        }
    }

    private static string BuildEmailRate(IReadOnlyList<string> nonEmptyValues)
    {
        if (nonEmptyValues.Count == 0)
        {
            return "N/A";
        }

        var validCount = nonEmptyValues.Count(value => IsValidAddressList(value));
        return $"{Math.Round((double)validCount / nonEmptyValues.Count * 100, 1):0.#}%";
    }

    private static string BuildDuplicateCount(IReadOnlyList<string> nonEmptyValues)
    {
        if (nonEmptyValues.Count == 0)
        {
            return "0";
        }

        var normalizedValues = nonEmptyValues
            .Select(value => value.Trim())
            .Where(value => value.Length > 0)
            .ToArray();
        var duplicateRows = normalizedValues
            .GroupBy(value => value, StringComparer.OrdinalIgnoreCase)
            .Sum(group => Math.Max(0, group.Count() - 1));
        return duplicateRows.ToString();
    }

    private static string BuildAttachmentExistsRate(IReadOnlyList<string> nonEmptyValues)
    {
        if (nonEmptyValues.Count == 0)
        {
            return "N/A";
        }

        var attachmentRows = nonEmptyValues
            .Select(SplitAttachmentPaths)
            .Where(paths => paths.Count > 0)
            .ToList();
        if (attachmentRows.Count == 0)
        {
            return "N/A";
        }

        var validRows = attachmentRows.Count(paths => paths.All(File.Exists));
        return $"{Math.Round((double)validRows / attachmentRows.Count * 100, 1):0.#}%";
    }

    private static bool IsValidAddressList(string rawValue)
    {
        var addresses = rawValue
            .Split([',', ';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(address => !string.IsNullOrWhiteSpace(address))
            .ToArray();
        return addresses.Length > 0 && addresses.All(EmailValidator.IsValid);
    }

    private static List<string> SplitAttachmentPaths(string rawValue)
    {
        return rawValue
            .Split([';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .ToList();
    }
}

public sealed record TagDetail(
    string Header,
    string SampleValue,
    string EmptyRate,
    string EmailRate,
    string DuplicateCount,
    string AttachmentExistsRate,
    string UsedIn);

public sealed record TagUsageSource(
    string Subject,
    string Body,
    string CcAddresses,
    string BccAddresses,
    string CcColumnName,
    string BccColumnName,
    string AttachmentColumnName);
