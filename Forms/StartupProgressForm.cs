using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

internal sealed class StartupProgressForm : Form
{
    private readonly Label _messageLabel = new()
    {
        AutoSize = true,
        Text = LocalizationService.T("Preparing main window..."),
        Margin = new Padding(0, 0, 0, 12)
    };

    private readonly ProgressBar _progressBar = new()
    {
        Dock = DockStyle.Fill,
        Height = 18,
        Minimum = 0,
        Maximum = 100,
        Style = ProgressBarStyle.Marquee,
        MarqueeAnimationSpeed = 30
    };

    public StartupProgressForm()
    {
        Text = "CsvMail Sender";
        Icon = AppIconProvider.LoadIcon();
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 118);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ControlBox = false;
        ShowInTaskbar = false;
        BackColor = UiStyle.AppBackground;
        ForeColor = UiStyle.Text;
        Font = UiStyle.AppFont;

        var titleLabel = new Label
        {
            AutoSize = true,
            Text = "CsvMail Sender",
            Font = UiStyle.HeadingFont,
            ForeColor = UiStyle.Text,
            Margin = new Padding(0, 0, 0, 8)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22, 18, 22, 18),
            RowCount = 3,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(_messageLabel, 0, 1);
        layout.Controls.Add(_progressBar, 0, 2);
        Controls.Add(layout);
    }

    public void SetMessage(string message)
    {
        _messageLabel.Text = LocalizationService.T(message);
        Refresh();
    }
}
