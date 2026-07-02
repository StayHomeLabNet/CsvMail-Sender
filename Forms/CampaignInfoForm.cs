using CsvMailSender.Models;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

public sealed class CampaignInfoForm : Form
{
    private readonly TextBox _txtProjectName = new() { Width = 340 };
    private readonly TextBox _txtCampaignName = new() { Width = 340 };
    private readonly TextBox _txtMemo = new()
    {
        Width = 340,
        Height = 120,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical
    };

    public CampaignInfoForm(SendCampaignInfo campaignInfo)
    {
        Text = "Campaign Info";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 300);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _txtProjectName.Text = campaignInfo.ProjectName;
        _txtCampaignName.Text = campaignInfo.CampaignName;
        _txtMemo.Text = campaignInfo.Memo;

        BuildUi();
        UiStyle.ApplyFormTheme(this);
    }

    public SendCampaignInfo ResultCampaignInfo { get; private set; } = new();

    private void BuildUi()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        AddRow(table, 0, "Project", _txtProjectName);
        AddRow(table, 1, "Campaign", _txtCampaignName);
        AddRow(table, 2, "Memo", _txtMemo);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var btnSave = new Button { Text = "Save" };
        UiStyle.ApplyButtonStyle(btnCancel, btnSave);
        btnSave.Click += (_, _) => SaveAndClose();
        buttons.Controls.Add(btnCancel);
        buttons.Controls.Add(btnSave);
        table.Controls.Add(buttons, 1, 3);

        Controls.Add(table);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private static void AddRow(TableLayoutPanel table, int row, string labelText, Control control)
    {
        table.Controls.Add(new Label { Text = labelText, AutoSize = true, Padding = new Padding(0, 8, 8, 0) }, 0, row);
        table.Controls.Add(control, 1, row);
        control.Margin = new Padding(4, 4, 4, 8);
    }

    private void SaveAndClose()
    {
        ResultCampaignInfo = new SendCampaignInfo
        {
            ProjectName = _txtProjectName.Text.Trim(),
            CampaignName = _txtCampaignName.Text.Trim(),
            Memo = _txtMemo.Text.Trim()
        };
        DialogResult = DialogResult.OK;
        Close();
    }
}
