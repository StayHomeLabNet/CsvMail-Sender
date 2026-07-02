using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class ScheduleSendForm : Form
{
    private readonly DateTimePicker _dtpScheduledAt = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy-MM-dd HH:mm",
        ShowUpDown = true,
        Width = 180
    };

    public DateTime ScheduledAt => _dtpScheduledAt.Value;

    public ScheduleSendForm()
    {
        Text = "Schedule Send";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 180);

        _dtpScheduledAt.Value = DateTime.Now.AddMinutes(5);

        var lblInfo = new Label
        {
            AutoSize = true,
            Text = "Choose when the selected mails should start sending."
        };

        var lblNote = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            Text = "The app needs to stay open until the scheduled time. You can still start immediately or cancel while waiting."
        };

        var btnSchedule = new Button { Text = "Schedule" };
        var btnCancel = new Button { Text = "Cancel" };
        UiStyle.ApplyButtonStyle(btnSchedule, btnCancel);

        btnSchedule.Click += (_, _) =>
        {
            if (_dtpScheduledAt.Value <= DateTime.Now)
            {
                MessageBox.Show(LocalizationService.T("Please choose a future date and time."), LocalizationService.T("Schedule Send"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        };
        btnCancel.Click += (_, _) => Close();

        var timePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0)
        };
        timePanel.Controls.Add(new Label { AutoSize = true, Text = "Start At", Padding = new Padding(0, 8, 8, 0) });
        timePanel.Controls.Add(_dtpScheduledAt);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Margin = new Padding(0)
        };
        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnSchedule);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(16)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(lblInfo, 0, 0);
        layout.Controls.Add(timePanel, 0, 1);
        layout.Controls.Add(lblNote, 0, 2);
        layout.Controls.Add(buttonPanel, 0, 3);

        Controls.Add(layout);
        UiStyle.ApplyFormTheme(this);
    }
}
