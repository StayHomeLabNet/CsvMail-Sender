namespace CsvMailSender.Controls;

public sealed class FixedHeightComboBox : ComboBox
{
    private const int DefaultHeight = 34;

    public FixedHeightComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        IntegralHeight = false;
        DrawMode = DrawMode.OwnerDrawFixed;
        ApplyHeight();
    }

    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        ApplyHeight();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyHeight();
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        e.DrawBackground();

        if (e.Index >= 0)
        {
            var text = GetItemText(Items[e.Index]);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                e.Font,
                e.Bounds,
                e.ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        e.DrawFocusRectangle();
    }

    private void ApplyHeight()
    {
        ItemHeight = Math.Max(18, DefaultHeight - 10);
        Height = DefaultHeight;
        MinimumSize = new Size(0, DefaultHeight);
    }
}
