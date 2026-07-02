using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

internal static class MainFormLayoutBuilder
{
    public static Control CreateSectionCard(string title, Control content)
    {
        return UiStyle.CreateTitledCard(title, content);
    }

    public static Control BuildTemplateEditorPanel(MainFormTemplateEditorLayoutParts parts)
    {
        var templateButtons = CreateButtonPanel(
            parts.NewTemplateButton,
            parts.SaveTemplateButton,
            parts.DuplicateTemplateButton,
            parts.DeleteTemplateButton,
            parts.TemplateHistoryButton,
            parts.ToggleTemplateDetailsButton);
        UiModeVisibility.MarkAdvanced(
            parts.DuplicateTemplateButton,
            parts.DeleteTemplateButton,
            parts.TemplateHistoryButton,
            parts.ToggleTemplateDetailsButton);

        var attachmentButtons = CreateButtonPanel(
            parts.AddAttachmentButton,
            parts.RemoveAttachmentButton,
            parts.ClearAttachmentsButton);

        var attachmentPanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Margin = new Padding(0)
        };
        attachmentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        attachmentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        attachmentPanel.Controls.Add(parts.CommonAttachmentsListBox, 0, 0);
        attachmentPanel.Controls.Add(attachmentButtons, 0, 1);
        parts.CommonAttachmentsListBox.Dock = DockStyle.Fill;

        var detailsPanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            Margin = new Padding(0)
        };
        detailsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        detailsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        AddRow(detailsPanel, 0, "Template Name", parts.TemplateNameTextBox);
        AddRow(detailsPanel, 1, "Subject", parts.SubjectTextBox);
        AddRow(detailsPanel, 2, "CC", parts.CcTextBox, advancedOnly: true);
        AddRow(detailsPanel, 3, "CC Column", parts.CcColumnComboBox, advancedOnly: true);
        AddRow(detailsPanel, 4, "BCC", parts.BccTextBox, advancedOnly: true);
        AddRow(detailsPanel, 5, "BCC Column", parts.BccColumnComboBox, advancedOnly: true);
        AddRow(detailsPanel, 6, "Body Format", parts.BodyFormatComboBox, advancedOnly: true);
        AddRow(detailsPanel, 7, "Required Tags", parts.RequiredTagsTextBox, advancedOnly: true);
        AddRow(detailsPanel, 8, "Attachment Column", parts.AttachmentColumnComboBox, advancedOnly: true);
        AddRow(detailsPanel, 9, "Common Attachments", attachmentPanel, advancedOnly: true);
        parts.SetTemplateDetailsPanel(detailsPanel);

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 2,
            Padding = new Padding(12)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, parts.DefaultBodyEditorHeight));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, parts.BodyResizeBarHeight));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddRow(panel, 0, "Template", parts.TemplateComboBox);
        AddRow(panel, 1, "Actions", templateButtons);
        panel.Controls.Add(detailsPanel, 1, 2);
        detailsPanel.Margin = new Padding(4, 4, 4, 8);

        var bodyLabel = CreateRowLabel("Body");
        bodyLabel.Padding = new Padding(0, 8, 8, 0);
        panel.Controls.Add(bodyLabel, 0, 3);
        panel.Controls.Add(parts.BodyTextBox, 1, 4);
        parts.BodyTextBox.Dock = DockStyle.Fill;
        parts.BodyTextBox.Margin = new Padding(4, 4, 4, 8);

        var bodyResizeBar = new Panel
        {
            Dock = DockStyle.Fill,
            Height = parts.BodyResizeBarHeight,
            Margin = new Padding(4, 0, 4, 6),
            BackColor = UiStyle.Splitter,
            Cursor = Cursors.HSplit
        };
        bodyResizeBar.MouseDown += (_, e) => parts.BodyResizeMouseDown(bodyResizeBar, e);
        bodyResizeBar.MouseMove += (_, _) => parts.BodyResizeMouseMove();
        bodyResizeBar.MouseUp += (_, _) => parts.BodyResizeMouseUp(bodyResizeBar);
        bodyResizeBar.MouseCaptureChanged += (_, _) => parts.BodyResizeCaptureChanged();
        panel.Controls.Add(bodyResizeBar, 1, 5);

        var tagsLabel = CreateRowLabel("Available Tags");
        tagsLabel.Padding = new Padding(0, 0, 8, 0);
        tagsLabel.Margin = new Padding(0, 4, 8, 0);
        var tagsPanel = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Margin = new Padding(0),
            Dock = DockStyle.Fill
        };
        tagsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tagsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tagsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ConfigureTagDetailsGrid(parts.TagDetailsGrid);
        UiModeVisibility.MarkAdvanced(parts.TagDetailsGrid);
        parts.TagDetailsGrid.Margin = new Padding(4, 4, 4, 12);
        parts.TagSearchTextBox.Margin = new Padding(4, 0, 4, 8);
        parts.AvailableTagsPanel.Dock = DockStyle.Fill;
        tagsPanel.Controls.Add(parts.TagSearchTextBox, 0, 0);
        tagsPanel.Controls.Add(parts.AvailableTagsPanel, 0, 1);
        tagsPanel.Controls.Add(parts.TagDetailsGrid, 0, 2);
        panel.Controls.Add(tagsLabel, 0, 6);
        panel.Controls.Add(tagsPanel, 1, 6);
        parts.SetTemplateEditorLayout(panel);

        return panel;
    }

    public static Control BuildCsvSettingsPanel(MainFormCsvSettingsLayoutParts parts)
    {
        return CsvSettingsPanelFactory.Build(new CsvSettingsPanelParts(
            parts.ProfileComboBox,
            parts.CsvPathTextBox,
            parts.DelimiterComboBox,
            parts.DetectedDelimiterLabel,
            parts.RowCountLabel,
            parts.ColumnCountLabel,
            parts.EmailColumnComboBox,
            parts.WatchFolderCheckBox,
            parts.CsvFilesCheckList,
            parts.SendIntervalControl,
            parts.MaxPerMinuteControl,
            parts.SameDomainWaitControl,
            parts.OnErrorComboBox,
            parts.SaveProfileButton,
            parts.DeleteProfileButton,
            parts.BrowseButton,
            parts.BrowseFolderButton,
            parts.CsvPreviewButton,
            parts.MailPreviewButton,
            parts.PreflightCheckButton,
            parts.StartSendButton));
    }

    public static FlowLayoutPanel CreateButtonPanel(params Control[] controls)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0)
        };

        if (controls.Length > 0)
        {
            panel.Controls.AddRange(controls);
        }

        return panel;
    }

    public static Label CreateRowLabel(string labelText)
    {
        return new Label
        {
            Text = labelText,
            AutoSize = true,
            Padding = new Padding(0, 8, 8, 0),
            Margin = new Padding(0, 0, 8, 0)
        };
    }

    public static void AddRow(TableLayoutPanel layout, int row, string labelText, Control control, bool advancedOnly = false)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = CreateRowLabel(labelText);
        var rowControl = control;
        if (advancedOnly)
        {
            rowControl = CreateAdvancedCell(control);
            UiModeVisibility.MarkAdvancedTemplateDetails(label, rowControl);
        }

        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(rowControl, 1, row);
        rowControl.Margin = new Padding(4, 4, 4, 8);
        if (!advancedOnly)
        {
            control.Margin = new Padding(4, 4, 4, 8);
        }
    }

    private static Control CreateAdvancedCell(Control control)
    {
        var cell = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Margin = new Padding(0)
        };
        cell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cell.Controls.Add(control, 0, 0);
        control.Margin = new Padding(0);
        return cell;
    }

    private static void ConfigureTagDetailsGrid(DataGridView grid)
    {
        if (grid.Columns.Count > 0)
        {
            return;
        }

        grid.Columns.Add("TagName", "Tag");
        grid.Columns.Add("SampleValue", "Sample");
        grid.Columns.Add("EmptyRate", "Empty %");
        grid.Columns.Add("EmailRate", "Email %");
        grid.Columns.Add("DuplicateCount", "Duplicates");
        grid.Columns.Add("AttachmentExistsRate", "Attachment Exists %");
        grid.Columns.Add("UsedIn", "Used In");
        grid.Columns["TagName"]!.Width = 180;
        grid.Columns["SampleValue"]!.Width = 300;
        grid.Columns["EmptyRate"]!.Width = 110;
        grid.Columns["EmailRate"]!.Width = 100;
        grid.Columns["DuplicateCount"]!.Width = 95;
        grid.Columns["AttachmentExistsRate"]!.Width = 150;
        grid.Columns["UsedIn"]!.Width = 220;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
        grid.ColumnHeadersHeight = 46;
    }
}

internal sealed record MainFormTemplateEditorLayoutParts(
    Button NewTemplateButton,
    Button SaveTemplateButton,
    Button DuplicateTemplateButton,
    Button DeleteTemplateButton,
    Button TemplateHistoryButton,
    Button ToggleTemplateDetailsButton,
    Button AddAttachmentButton,
    Button RemoveAttachmentButton,
    Button ClearAttachmentsButton,
    ComboBox TemplateComboBox,
    TextBox TemplateNameTextBox,
    TextBox SubjectTextBox,
    TextBox CcTextBox,
    ComboBox CcColumnComboBox,
    TextBox BccTextBox,
    ComboBox BccColumnComboBox,
    ComboBox BodyFormatComboBox,
    TextBox RequiredTagsTextBox,
    ComboBox AttachmentColumnComboBox,
    ListBox CommonAttachmentsListBox,
    TextBox BodyTextBox,
    TextBox TagSearchTextBox,
    FlowLayoutPanel AvailableTagsPanel,
    DataGridView TagDetailsGrid,
    int DefaultBodyEditorHeight,
    int BodyResizeBarHeight,
    Action<TableLayoutPanel> SetTemplateEditorLayout,
    Action<TableLayoutPanel> SetTemplateDetailsPanel,
    Action<Panel, MouseEventArgs> BodyResizeMouseDown,
    Action BodyResizeMouseMove,
    Action<Panel> BodyResizeMouseUp,
    Action BodyResizeCaptureChanged);

internal sealed record MainFormCsvSettingsLayoutParts(
    ComboBox ProfileComboBox,
    TextBox CsvPathTextBox,
    ComboBox DelimiterComboBox,
    Label DetectedDelimiterLabel,
    Label RowCountLabel,
    Label ColumnCountLabel,
    ComboBox EmailColumnComboBox,
    CheckBox WatchFolderCheckBox,
    CheckedListBox CsvFilesCheckList,
    Control SendIntervalControl,
    Control MaxPerMinuteControl,
    Control SameDomainWaitControl,
    ComboBox OnErrorComboBox,
    Button SaveProfileButton,
    Button DeleteProfileButton,
    Button BrowseButton,
    Button BrowseFolderButton,
    Button CsvPreviewButton,
    Button MailPreviewButton,
    Button PreflightCheckButton,
    Button StartSendButton);
