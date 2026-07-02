using CsvMailSender.Controls;
using CsvMailSender.Models;

namespace CsvMailSender.Forms;

internal sealed class TemplateEditorAdapter
{
    private readonly TextBox _nameTextBox;
    private readonly TextBox _subjectTextBox;
    private readonly TextBox _ccTextBox;
    private readonly TextBox _bccTextBox;
    private readonly TextBox _requiredTagsTextBox;
    private readonly TextBox _bodyTextBox;
    private readonly FixedHeightComboBox _bodyFormatComboBox;
    private readonly FixedHeightComboBox _ccColumnComboBox;
    private readonly FixedHeightComboBox _bccColumnComboBox;
    private readonly FixedHeightComboBox _attachmentColumnComboBox;
    private readonly ListBox _commonAttachmentsListBox;

    public TemplateEditorAdapter(
        TextBox nameTextBox,
        TextBox subjectTextBox,
        TextBox ccTextBox,
        TextBox bccTextBox,
        TextBox requiredTagsTextBox,
        TextBox bodyTextBox,
        FixedHeightComboBox bodyFormatComboBox,
        FixedHeightComboBox ccColumnComboBox,
        FixedHeightComboBox bccColumnComboBox,
        FixedHeightComboBox attachmentColumnComboBox,
        ListBox commonAttachmentsListBox)
    {
        _nameTextBox = nameTextBox;
        _subjectTextBox = subjectTextBox;
        _ccTextBox = ccTextBox;
        _bccTextBox = bccTextBox;
        _requiredTagsTextBox = requiredTagsTextBox;
        _bodyTextBox = bodyTextBox;
        _bodyFormatComboBox = bodyFormatComboBox;
        _ccColumnComboBox = ccColumnComboBox;
        _bccColumnComboBox = bccColumnComboBox;
        _attachmentColumnComboBox = attachmentColumnComboBox;
        _commonAttachmentsListBox = commonAttachmentsListBox;
    }

    public string TemplateName => _nameTextBox.Text.Trim();

    public MailTemplate BuildTemplate()
    {
        var name = TemplateName;
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Please enter a template name.");
        }

        return new MailTemplate
        {
            Name = name,
            Subject = _subjectTextBox.Text,
            Body = _bodyTextBox.Text,
            BodyFormat = GetBodyFormat(),
            CcAddresses = _ccTextBox.Text,
            BccAddresses = _bccTextBox.Text,
            CcColumnName = GetSelectedCcColumnName(),
            BccColumnName = GetSelectedBccColumnName(),
            AttachmentColumnName = GetSelectedAttachmentColumnName(),
            CommonAttachmentPaths = GetCommonAttachmentPaths(),
            RequiredTags = GetRequiredTags()
        };
    }

    public TemplateDraftState BuildDraft()
    {
        return new TemplateDraftState
        {
            Name = _nameTextBox.Text,
            Subject = _subjectTextBox.Text,
            Body = _bodyTextBox.Text,
            BodyFormat = GetBodyFormat(),
            CcAddresses = _ccTextBox.Text,
            BccAddresses = _bccTextBox.Text,
            CcColumnName = GetSelectedCcColumnName(),
            BccColumnName = GetSelectedBccColumnName(),
            AttachmentColumnName = GetSelectedAttachmentColumnName(),
            CommonAttachmentPaths = GetCommonAttachmentPaths(),
            RequiredTags = GetRequiredTags()
        };
    }

    public void ApplyTemplate(MailTemplate template, IReadOnlyList<string> csvHeaders)
    {
        _nameTextBox.Text = template.Name;
        _subjectTextBox.Text = template.Subject;
        _ccTextBox.Text = template.CcAddresses;
        _bccTextBox.Text = template.BccAddresses;
        _requiredTagsTextBox.Text = JoinRequiredTags(template.RequiredTags);
        _bodyTextBox.Text = template.Body;
        _bodyFormatComboBox.SelectedItem = template.BodyFormat;
        UpdateColumnChoices(csvHeaders);
        SetCcColumnSelection(template.CcColumnName);
        SetBccColumnSelection(template.BccColumnName);
        SetAttachmentColumnSelection(template.AttachmentColumnName);
        SetCommonAttachmentList(template.CommonAttachmentPaths);
    }

    public void ApplyDraft(TemplateDraftState draft, IReadOnlyList<string> csvHeaders)
    {
        _nameTextBox.Text = draft.Name;
        _subjectTextBox.Text = draft.Subject;
        _ccTextBox.Text = draft.CcAddresses;
        _bccTextBox.Text = draft.BccAddresses;
        _requiredTagsTextBox.Text = JoinRequiredTags(draft.RequiredTags);
        _bodyTextBox.Text = draft.Body;
        _bodyFormatComboBox.SelectedItem = draft.BodyFormat;
        UpdateColumnChoices(csvHeaders);
        SetCcColumnSelection(draft.CcColumnName);
        SetBccColumnSelection(draft.BccColumnName);
        SetAttachmentColumnSelection(draft.AttachmentColumnName);
        SetCommonAttachmentList(draft.CommonAttachmentPaths);
    }

    public void UpdateColumnChoices(IReadOnlyList<string> csvHeaders)
    {
        var selectedCcColumn = GetSelectedCcColumnName();
        var selectedBccColumn = GetSelectedBccColumnName();
        var selectedAttachmentColumn = GetSelectedAttachmentColumnName();
        var items = new List<string> { string.Empty };
        items.AddRange(csvHeaders);

        SetColumnChoices(_ccColumnComboBox, items, selectedCcColumn);
        SetColumnChoices(_bccColumnComboBox, items, selectedBccColumn);
        SetColumnChoices(_attachmentColumnComboBox, items, selectedAttachmentColumn);
    }

    public void SetCommonAttachmentList(IEnumerable<string> attachmentPaths)
    {
        _commonAttachmentsListBox.Items.Clear();
        foreach (var path in attachmentPaths.Where(path => !string.IsNullOrWhiteSpace(path)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            _commonAttachmentsListBox.Items.Add(path);
        }
    }

    public bool AddCommonAttachments(IWin32Window owner)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "All files|*.*",
            Multiselect = true
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return false;
        }

        var changed = false;
        var existing = _commonAttachmentsListBox.Items.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var fileName in dialog.FileNames)
        {
            if (existing.Add(fileName))
            {
                _commonAttachmentsListBox.Items.Add(fileName);
                changed = true;
            }
        }

        return changed;
    }

    public bool RemoveSelectedCommonAttachment()
    {
        if (_commonAttachmentsListBox.SelectedItem is null)
        {
            return false;
        }

        var selectedIndex = _commonAttachmentsListBox.SelectedIndex;
        if (selectedIndex < 0)
        {
            return false;
        }

        _commonAttachmentsListBox.Items.RemoveAt(selectedIndex);
        return true;
    }

    public bool ClearCommonAttachments()
    {
        if (_commonAttachmentsListBox.Items.Count == 0)
        {
            return false;
        }

        _commonAttachmentsListBox.Items.Clear();
        return true;
    }

    public string GetSelectedCcColumnName()
    {
        return GetSelectedColumnName(_ccColumnComboBox);
    }

    public string GetSelectedBccColumnName()
    {
        return GetSelectedColumnName(_bccColumnComboBox);
    }

    public string GetSelectedAttachmentColumnName()
    {
        return GetSelectedColumnName(_attachmentColumnComboBox);
    }

    private MailBodyFormat GetBodyFormat()
    {
        return _bodyFormatComboBox.SelectedItem is MailBodyFormat format ? format : MailBodyFormat.Text;
    }

    private List<string> GetCommonAttachmentPaths()
    {
        return _commonAttachmentsListBox.Items.Cast<string>().ToList();
    }

    private List<string> GetRequiredTags()
    {
        return _requiredTagsTextBox.Text
            .Split([',', ';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(NormalizeRequiredTag)
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string JoinRequiredTags(IEnumerable<string>? tags)
    {
        return string.Join(", ", (tags ?? [])
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(NormalizeRequiredTag)
            .Distinct(StringComparer.OrdinalIgnoreCase));
    }

    private static string NormalizeRequiredTag(string tag)
    {
        var result = tag.Trim();
        if (result.StartsWith("[[", StringComparison.Ordinal) && result.EndsWith("]]", StringComparison.Ordinal) && result.Length > 4)
        {
            result = result[2..^2].Trim();
        }

        return result;
    }

    private void SetCcColumnSelection(string? ccColumnName)
    {
        SetColumnSelection(_ccColumnComboBox, ccColumnName);
    }

    private void SetBccColumnSelection(string? bccColumnName)
    {
        SetColumnSelection(_bccColumnComboBox, bccColumnName);
    }

    private void SetAttachmentColumnSelection(string? attachmentColumnName)
    {
        SetColumnSelection(_attachmentColumnComboBox, attachmentColumnName);
    }

    private static void SetColumnChoices(FixedHeightComboBox comboBox, IReadOnlyList<string> items, string selectedValue)
    {
        comboBox.DataSource = null;
        comboBox.DataSource = items.ToList();
        SetColumnSelection(comboBox, selectedValue);
    }

    private static void SetColumnSelection(FixedHeightComboBox comboBox, string? columnName)
    {
        var target = columnName ?? string.Empty;
        if (comboBox.Items.Count == 0)
        {
            return;
        }

        if (comboBox.Items.Cast<string>().Any(item => string.Equals(item, target, StringComparison.OrdinalIgnoreCase)))
        {
            comboBox.SelectedItem = comboBox.Items.Cast<string>()
                .First(item => string.Equals(item, target, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            comboBox.SelectedIndex = 0;
        }
    }

    private static string GetSelectedColumnName(FixedHeightComboBox comboBox)
    {
        return Convert.ToString(comboBox.SelectedItem) ?? string.Empty;
    }
}
