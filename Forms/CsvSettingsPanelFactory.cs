namespace CsvMailSender.Forms;

internal static class CsvSettingsPanelFactory
{
    public static Control Build(CsvSettingsPanelParts parts)
    {
        var hintLabel = new Label
        {
            AutoSize = true,
            Text = "Tip: Click the separator to hide or show the left panel.",
            ForeColor = SystemColors.GrayText,
            MinimumSize = new Size(0, 32),
            Padding = new Padding(0, 0, 0, 8),
            Margin = new Padding(4, 12, 4, 18)
        };

        var csvFilePanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Margin = new Padding(0)
        };
        csvFilePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        csvFilePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        csvFilePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        csvFilePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        csvFilePanel.Controls.Add(parts.CsvPathTextBox, 0, 0);
        csvFilePanel.Controls.Add(parts.BrowseButton, 0, 1);
        csvFilePanel.Controls.Add(parts.BrowseFolderButton, 0, 2);
        parts.CsvPathTextBox.Dock = DockStyle.Fill;
        parts.BrowseButton.Anchor = AnchorStyles.Left;
        parts.BrowseFolderButton.Anchor = AnchorStyles.Left;

        var detectedPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0) };
        detectedPanel.Controls.Add(parts.DetectedDelimiterLabel);

        var delimiterPanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Margin = new Padding(0)
        };
        delimiterPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        delimiterPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        delimiterPanel.Controls.Add(parts.DelimiterComboBox, 0, 0);
        delimiterPanel.Controls.Add(detectedPanel, 0, 1);

        var infoPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0) };
        infoPanel.Controls.AddRange([parts.RowCountLabel, parts.ColumnCountLabel]);

        var profileButtons = CreateButtonPanel(parts.SaveProfileButton, parts.DeleteProfileButton);
        var profilePanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Margin = new Padding(0)
        };
        profilePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        profilePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        profilePanel.Controls.Add(parts.ProfileComboBox, 0, 0);
        profilePanel.Controls.Add(profileButtons, 0, 1);

        parts.WatchFolderCheckBox.AutoSize = true;
        parts.WatchFolderCheckBox.Visible = false;
        parts.WatchFolderCheckBox.Margin = new Padding(4, 0, 4, 8);

        parts.CsvFilesCheckList.CheckOnClick = true;
        parts.CsvFilesCheckList.Height = 120;
        parts.CsvFilesCheckList.Visible = false;

        var previewButtons = CreateButtonPanel(parts.CsvPreviewButton, parts.MailPreviewButton);
        var sendButtons = CreateButtonPanel(parts.PreflightCheckButton, parts.StartSendButton);

        var actionsPanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Margin = new Padding(0)
        };
        actionsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actionsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actionsPanel.Controls.Add(previewButtons, 0, 0);
        actionsPanel.Controls.Add(sendButtons, 0, 1);

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 2,
            Padding = new Padding(12, 12, 12, 32)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        AddRow(panel, 0, "Load Profile", profilePanel, advancedOnly: true);
        AddRow(panel, 1, "CSV File", csvFilePanel, fillWidth: true, rightInset: 30);
        AddRow(panel, 2, "Delimiter", delimiterPanel);
        AddRow(panel, 3, "CSV Info", infoPanel);
        AddRow(panel, 4, "Email Column", parts.EmailColumnComboBox, fillWidth: true);
        AddRow(panel, 5, "Folder Watch", parts.WatchFolderCheckBox, advancedOnly: true);
        AddRow(panel, 6, "CSV Files", parts.CsvFilesCheckList, advancedOnly: true);
        AddRow(panel, 7, "Interval (sec)", parts.SendIntervalControl);
        AddRow(panel, 8, "Max / Min", parts.MaxPerMinuteControl, advancedOnly: true);
        AddRow(panel, 9, "Same Domain Wait", parts.SameDomainWaitControl, advancedOnly: true);
        AddRow(panel, 10, "On Error", parts.OnErrorComboBox, advancedOnly: true);
        AddRow(panel, 11, "Actions", actionsPanel);
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(hintLabel, 1, 12);

        return panel;
    }

    private static FlowLayoutPanel CreateButtonPanel(params Control[] controls)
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

    private static Label CreateRowLabel(string labelText)
    {
        return new Label
        {
            Text = labelText,
            AutoSize = true,
            Padding = new Padding(0, 8, 8, 0),
            Margin = new Padding(0, 0, 8, 0)
        };
    }

    private static void AddRow(TableLayoutPanel layout, int row, string labelText, Control control, bool advancedOnly = false, bool fillWidth = false, int rightInset = 0)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = CreateRowLabel(labelText);
        var rowControl = control;
        if (advancedOnly)
        {
            rowControl = CreateAdvancedCell(control);
            UiModeVisibility.MarkAdvanced(label, rowControl);
        }

        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(rowControl, 1, row);
        if (fillWidth)
        {
            rowControl.Dock = DockStyle.Fill;
        }

        rowControl.Margin = new Padding(4, 4, 4 + rightInset, 8);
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
}

internal sealed record CsvSettingsPanelParts(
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
