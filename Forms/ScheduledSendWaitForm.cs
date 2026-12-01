using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class ScheduledSendWaitForm : Form
{
    private readonly DateTime _scheduledAt;
    private readonly Label _lblScheduledAt = new() { AutoSize = true };
    private readonly Label _lblCountdown = new()
    {
        AutoSize = true,
        Font = new Font(SystemFonts.DefaultFont.FontFamily, 14F, FontStyle.Bold)
    };
    private readonly Label _lblNote = new()
    {
        AutoSize = true,
        MaximumSize = new Size(420, 0),
        Text = "Keep this window open until the send starts. You can start immediately or cancel the scheduled send."
    };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };

    public ScheduledSendWaitForm(DateTime scheduledAt)
    {
        _scheduledAt = scheduledAt;

        Text = "Waiting To Send";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 210);

        _lblScheduledAt.Text = $"{LocalizationService.T("Scheduled Start")}: {_scheduledAt:yyyy-MM-dd HH:mm:ss}";

        var btnStartNow = new Button { Text = "Start Now" };
        var btnCancel = new Button { Text = "Cancel Schedule" };
        UiStyle.ApplyButtonStyle(btnStartNow, btnCancel);

        btnStartNow.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };
        btnCancel.Click += (_, _) => Close();

        _timer.Tick += (_, _) => UpdateCountdown();
        Shown += (_, _) =>
        {
            UpdateCountdown();
            _timer.Start();
        };
        FormClosed += (_, _) => _timer.Stop();

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Margin = new Padding(0)
        };
        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnStartNow);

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
        layout.Controls.Add(_lblScheduledAt, 0, 0);
        layout.Controls.Add(_lblCountdown, 0, 1);
        layout.Controls.Add(_lblNote, 0, 2);
        layout.Controls.Add(buttonPanel, 0, 3);

        Controls.Add(layout);
        UiStyle.ApplyFormTheme(this);
    }

    private void UpdateCountdown()
    {
        var remaining = _scheduledAt - DateTime.Now;
        if (remaining <= TimeSpan.Zero)
        {
            _lblCountdown.Text = LocalizationService.T("Starting send now...");
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        _lblCountdown.Text = $"{LocalizationService.T("Time Remaining")}: {remaining:dd\\.hh\\:mm\\:ss}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}
