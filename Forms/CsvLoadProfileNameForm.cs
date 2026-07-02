using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

internal sealed class CsvLoadProfileNameForm : Form
{
    private readonly TextBox _txtName = new() { Width = 280 };

    public CsvLoadProfileNameForm(string initialName)
    {
        Text = "Save CSV Load Profile";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 140);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _txtName.Text = initialName;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(12)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Profile Name", AutoSize = true, Padding = new Padding(0, 8, 8, 0) }, 0, 0);
        layout.Controls.Add(_txtName, 1, 0);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var btnSave = new Button { Text = "Save" };
        UiStyle.ApplyButtonStyle(btnCancel, btnSave);
        btnSave.Click += (_, _) => SaveAndClose();
        buttons.Controls.Add(btnCancel);
        buttons.Controls.Add(btnSave);
        layout.Controls.Add(buttons, 1, 1);

        Controls.Add(layout);
        UiStyle.ApplyFormTheme(this);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    public string ProfileName { get; private set; } = string.Empty;

    private void SaveAndClose()
    {
        var name = _txtName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(LocalizationService.T("Please enter a profile name."), LocalizationService.T("CSV Load Profile"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ProfileName = name;
        DialogResult = DialogResult.OK;
        Close();
    }
}
