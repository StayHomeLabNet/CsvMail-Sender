using CsvMailSender.Utils;

namespace CsvMailSender.Controls;

public sealed class CardPanel : Panel
{
    public CardPanel()
    {
        DoubleBuffered = true;
        BackColor = UiStyle.Surface;
        Padding = new Padding(1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        using var pen = new Pen(UiStyle.Border);
        var rectangle = ClientRectangle;
        rectangle.Width -= 1;
        rectangle.Height -= 1;
        e.Graphics.DrawRectangle(pen, rectangle);
    }
}
