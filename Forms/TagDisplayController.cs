using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

internal sealed class TagDisplayController
{
    private readonly FlowLayoutPanel _availableTagsPanel;
    private readonly TextBox _tagSearchTextBox;
    private readonly DataGridView _tagDetailsGrid;
    private readonly ToolTip _tagToolTip;
    private readonly TagDetailsBuilder _tagDetailsBuilder;
    private readonly TemplateTagInsertionController _tagInsertion;
    private readonly Func<CsvDataSet?> _getCurrentCsv;
    private readonly Func<TagUsageSource> _getTagUsageSource;

    public TagDisplayController(
        FlowLayoutPanel availableTagsPanel,
        TextBox tagSearchTextBox,
        DataGridView tagDetailsGrid,
        ToolTip tagToolTip,
        TagDetailsBuilder tagDetailsBuilder,
        TemplateTagInsertionController tagInsertion,
        Func<CsvDataSet?> getCurrentCsv,
        Func<TagUsageSource> getTagUsageSource)
    {
        _availableTagsPanel = availableTagsPanel;
        _tagSearchTextBox = tagSearchTextBox;
        _tagDetailsGrid = tagDetailsGrid;
        _tagToolTip = tagToolTip;
        _tagDetailsBuilder = tagDetailsBuilder;
        _tagInsertion = tagInsertion;
        _getCurrentCsv = getCurrentCsv;
        _getTagUsageSource = getTagUsageSource;
    }

    public void UpdateAvailableTags(bool includeDetails = true)
    {
        _availableTagsPanel.SuspendLayout();
        ClearAvailableTagControls();
        _tagDetailsGrid.Rows.Clear();

        var filter = _tagSearchTextBox.Text.Trim();
        var currentCsv = _getCurrentCsv();

        if (currentCsv is null || currentCsv.Headers.Length == 0)
        {
            _availableTagsPanel.Controls.Add(new Label
            {
                AutoSize = true,
                Text = LocalizationService.T("No CSV loaded."),
                Margin = new Padding(4, 8, 4, 4)
            });
            _tagDetailsGrid.Visible = false;
            _availableTagsPanel.ResumeLayout();
            return;
        }

        var headers = currentCsv.Headers
            .Where(header => string.IsNullOrWhiteSpace(filter) || header.Contains(filter, StringComparison.CurrentCultureIgnoreCase))
            .ToArray();
        if (headers.Length == 0)
        {
            _availableTagsPanel.Controls.Add(new Label
            {
                AutoSize = true,
                Text = LocalizationService.T("No matching tags."),
                Margin = new Padding(4, 8, 4, 4)
            });
            _tagDetailsGrid.Visible = false;
            _availableTagsPanel.ResumeLayout();
            return;
        }

        foreach (var header in headers)
        {
            _availableTagsPanel.Controls.Add(CreateTagButton(header));
        }

        if (!includeDetails)
        {
            _tagDetailsGrid.Visible = false;
            _availableTagsPanel.ResumeLayout();
            return;
        }

        var tagDetails = _tagDetailsBuilder.Build(currentCsv, filter, _getTagUsageSource());
        foreach (var tagDetail in tagDetails)
        {
            _tagDetailsGrid.Rows.Add(
                tagDetail.Header,
                tagDetail.SampleValue,
                tagDetail.EmptyRate,
                tagDetail.EmailRate,
                tagDetail.DuplicateCount,
                tagDetail.AttachmentExistsRate,
                tagDetail.UsedIn);
        }

        _tagDetailsGrid.Visible = true;
        _availableTagsPanel.ResumeLayout();
    }

    private void ClearAvailableTagControls()
    {
        var existingControls = _availableTagsPanel.Controls.Cast<Control>().ToArray();
        _availableTagsPanel.Controls.Clear();
        foreach (var control in existingControls)
        {
            _tagToolTip.SetToolTip(control, null);
            control.Dispose();
        }
    }

    private Button CreateTagButton(string header)
    {
        var tagText = $"[[{header}]]";
        var button = new Button
        {
            Text = tagText,
            AutoSize = true,
            Margin = new Padding(4)
        };

        UiStyle.ApplyButtonStyle(button);
        _tagToolTip.SetToolTip(button, $"Column: {header}{Environment.NewLine}Insert at the current cursor position in Subject or Body");
        button.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
            {
                _tagInsertion.InsertAtCurrentCursor(tagText);
            }
        };
        return button;
    }
}
