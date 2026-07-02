using CsvMailSender.Models;

namespace CsvMailSender.Services;

public sealed class GeneratedMailBuilder
{
    private readonly TemplateRenderer _templateRenderer;

    public GeneratedMailBuilder(TemplateRenderer templateRenderer)
    {
        _templateRenderer = templateRenderer;
    }

    public List<GeneratedMail> Build(CsvDataSet csvDataSet, MailTemplate template, string emailColumnName)
    {
        return csvDataSet.Rows
            .Select(row => _templateRenderer.Render(row, template, emailColumnName))
            .ToList();
    }
}
