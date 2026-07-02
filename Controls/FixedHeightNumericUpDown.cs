namespace CsvMailSender.Controls;

public sealed class FixedHeightNumericUpDown : NumericUpDown
{
    private const int DefaultHeight = 34;

    public FixedHeightNumericUpDown()
    {
        AutoSize = false;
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

    private void ApplyHeight()
    {
        Height = DefaultHeight;
        MinimumSize = new Size(0, DefaultHeight);
    }
}
