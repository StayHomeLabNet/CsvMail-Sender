using CsvMailSender.Controls;
using CsvMailSender.Services;

namespace CsvMailSender.Utils;

public static class UiStyle
{
    public const int ControlHeight = 34;
    public static readonly Color AppBackground = Color.FromArgb(247, 249, 252);
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceMuted = Color.FromArgb(239, 244, 248);
    public static readonly Color Border = Color.FromArgb(211, 220, 230);
    public static readonly Color Text = Color.FromArgb(25, 35, 45);
    public static readonly Color MutedText = Color.FromArgb(91, 104, 118);
    public static readonly Color Accent = Color.FromArgb(28, 119, 195);
    public static readonly Color AccentHover = Color.FromArgb(20, 97, 165);
    public static readonly Color Splitter = Color.FromArgb(184, 199, 214);
    public static readonly Color Success = Color.FromArgb(35, 126, 82);
    public static readonly Color SuccessSurface = Color.FromArgb(231, 246, 239);
    public static readonly Color Warning = Color.FromArgb(172, 111, 22);
    public static readonly Color WarningSurface = Color.FromArgb(255, 246, 222);
    public static readonly Color Error = Color.FromArgb(185, 54, 67);
    public static readonly Color ErrorSurface = Color.FromArgb(255, 235, 238);
    public static readonly Font AppFont = new("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font HeadingFont = new("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);

    public static void ApplyButtonStyle(params Button[] buttons)
    {
        foreach (var button in buttons)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(96, ControlHeight);
            button.Padding = new Padding(10, 4, 10, 4);
            button.Margin = new Padding(4);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = SurfaceMuted;
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(224, 233, 242);
            button.BackColor = Surface;
            button.ForeColor = Text;
            button.Font = AppFont;
            button.UseVisualStyleBackColor = false;
        }
    }

    public static void ApplyPrimaryButtonStyle(params Button[] buttons)
    {
        foreach (var button in buttons)
        {
            ApplyButtonStyle(button);
            button.BackColor = Accent;
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = Accent;
            button.FlatAppearance.MouseOverBackColor = AccentHover;
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(15, 80, 140);
        }
    }

    public static void ApplyComboBoxStyle(params ComboBox[] comboBoxes)
    {
        foreach (var comboBox in comboBoxes)
        {
            comboBox.IntegralHeight = false;
            comboBox.Height = ControlHeight;
            comboBox.MinimumSize = new Size(0, ControlHeight);
            comboBox.Margin = new Padding(4);
            comboBox.BackColor = Surface;
            comboBox.ForeColor = Text;
            comboBox.Font = AppFont;
        }
    }

    public static void ApplyNumericStyle(params NumericUpDown[] numericUpDowns)
    {
        foreach (var numeric in numericUpDowns)
        {
            numeric.Height = ControlHeight;
            numeric.MinimumSize = new Size(0, ControlHeight);
            numeric.Margin = new Padding(4);
            numeric.BackColor = Surface;
            numeric.ForeColor = Text;
            numeric.Font = AppFont;
        }
    }

    public static void ApplyFormTheme(Form form, bool applyLocalization = true)
    {
        form.BackColor = AppBackground;
        form.ForeColor = Text;
        form.Font = AppFont;
        ApplyThemeToControl(form, isInsideCard: false);
        if (applyLocalization)
        {
            LocalizationService.Apply(form);
        }
    }

    public static void ApplyGridStyle(DataGridView grid)
    {
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor = SurfaceMuted;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
        grid.ColumnHeadersDefaultCellStyle.Font = HeadingFont;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 6, 4, 6);
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
        grid.ColumnHeadersHeight = Math.Max(grid.ColumnHeadersHeight, 40);
        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.ForeColor = Text;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(218, 236, 250);
        grid.DefaultCellStyle.SelectionForeColor = Text;
        grid.DefaultCellStyle.Padding = new Padding(4, 3, 4, 3);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 254);
        grid.RowTemplate.Height = 30;
    }

    public static Control CreateTitledCard(string title, Control content)
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            Margin = new Padding(0)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Surface
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var titleLabel = new Label
        {
            AutoSize = true,
            Text = title,
            Font = HeadingFont,
            ForeColor = Text,
            Margin = new Padding(0, 0, 0, 10)
        };

        content.Dock = DockStyle.Fill;
        content.Margin = new Padding(0);
        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(content, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private static void ApplyThemeToControl(Control control, bool isInsideCard)
    {
        var childControlsAreInsideCard = isInsideCard;
        switch (control)
        {
            case CardPanel card:
                card.BackColor = Surface;
                card.ForeColor = Text;
                card.Font = AppFont;
                childControlsAreInsideCard = true;
                break;
            case Button button:
                ApplyButtonStyle(button);
                if (IsPrimaryButtonText(button.Text))
                {
                    ApplyPrimaryButtonStyle(button);
                }
                break;
            case ComboBox comboBox:
                ApplyComboBoxStyle(comboBox);
                break;
            case NumericUpDown numeric:
                ApplyNumericStyle(numeric);
                break;
            case DataGridView grid:
                ApplyGridStyle(grid);
                break;
            case TextBox textBox:
                textBox.BackColor = Surface;
                textBox.ForeColor = Text;
                textBox.BorderStyle = BorderStyle.FixedSingle;
                textBox.Font = AppFont;
                textBox.Margin = new Padding(4);
                break;
            case CheckedListBox checkedListBox:
                checkedListBox.BackColor = Surface;
                checkedListBox.ForeColor = Text;
                checkedListBox.BorderStyle = BorderStyle.FixedSingle;
                checkedListBox.Font = AppFont;
                break;
            case ListBox listBox:
                listBox.BackColor = Surface;
                listBox.ForeColor = Text;
                listBox.BorderStyle = BorderStyle.FixedSingle;
                listBox.Font = AppFont;
                break;
            case GroupBox groupBox:
                groupBox.BackColor = AppBackground;
                groupBox.ForeColor = Text;
                groupBox.Font = HeadingFont;
                break;
            case Label label:
                label.BackColor = Color.Transparent;
                label.ForeColor = label.ForeColor == SystemColors.ControlText ? MutedText : label.ForeColor;
                label.Font = AppFont;
                break;
            case CheckBox checkBox:
                checkBox.BackColor = Color.Transparent;
                checkBox.ForeColor = Text;
                checkBox.Font = AppFont;
                break;
            case DateTimePicker dateTimePicker:
                dateTimePicker.BackColor = Surface;
                dateTimePicker.ForeColor = Text;
                dateTimePicker.Font = AppFont;
                dateTimePicker.Height = ControlHeight;
                break;
            case MenuStrip menu:
                menu.BackColor = Surface;
                menu.ForeColor = Text;
                menu.Font = AppFont;
                break;
            case ToolStrip toolStrip:
                toolStrip.BackColor = Surface;
                toolStrip.ForeColor = Text;
                toolStrip.Font = AppFont;
                break;
            case TabControl tabControl:
                tabControl.Font = AppFont;
                break;
            case Panel or TableLayoutPanel or FlowLayoutPanel:
                control.BackColor = isInsideCard ? Surface : AppBackground;
                control.ForeColor = Text;
                control.Font = AppFont;
                break;
        }

        foreach (Control child in control.Controls)
        {
            ApplyThemeToControl(child, childControlsAreInsideCard);
        }
    }

    private static bool IsPrimaryButtonText(string text)
    {
        var englishText = LocalizationService.ToEnglish(text);
        return englishText is "Start Send" or "Schedule Send" or "Schedule" or "Save" or "Save Template" or "Test Send";
    }
}
