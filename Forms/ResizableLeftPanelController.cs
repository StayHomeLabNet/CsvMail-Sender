namespace CsvMailSender.Forms;

internal sealed class ResizableLeftPanelController
{
    public const int DefaultLeftColumnWidth = 440;
    public const int SplitterBarWidth = 8;

    private const int MinimumLeftColumnWidth = 220;
    private const int MinimumRightColumnWidth = 320;

    private readonly TableLayoutPanel _layout;
    private readonly Control _leftPanel;
    private readonly Control _rightPanel;
    private readonly Panel _splitterBar;

    private int _leftColumnWidth = DefaultLeftColumnWidth;
    private int _lastExpandedLeftColumnWidth = DefaultLeftColumnWidth;
    private bool _isDraggingSplitter;
    private int _splitterDragOffset;
    private bool _splitterDragMoved;

    public ResizableLeftPanelController(
        TableLayoutPanel layout,
        Control leftPanel,
        Control rightPanel,
        Panel splitterBar)
    {
        _layout = layout;
        _leftPanel = leftPanel;
        _rightPanel = rightPanel;
        _splitterBar = splitterBar;

        AttachSplitterEvents();
    }

    public event EventHandler? CollapsedChanged;

    public bool IsCollapsed { get; private set; }

    public void Toggle()
    {
        IsCollapsed = !IsCollapsed;
        ApplyLayout();
        CollapsedChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyLayout()
    {
        if (IsCollapsed)
        {
            _leftPanel.Visible = false;
            _layout.ColumnStyles[0].Width = 0;
            _layout.ColumnStyles[1].Width = SplitterBarWidth;
            _splitterBar.Visible = true;
            _rightPanel.Margin = new Padding(6, 0, 0, 0);
            return;
        }

        _leftPanel.Visible = true;
        _splitterBar.Visible = true;
        _layout.ColumnStyles[1].Width = SplitterBarWidth;
        _rightPanel.Margin = new Padding(6, 0, 0, 0);
        SetLeftColumnWidth(_lastExpandedLeftColumnWidth);
    }

    public void SetLeftColumnWidth(int requestedWidth)
    {
        if (IsCollapsed)
        {
            return;
        }

        var availableWidth = _layout.ClientSize.Width;
        if (availableWidth <= 0)
        {
            return;
        }

        var maxLeftWidth = Math.Max(MinimumLeftColumnWidth, availableWidth - SplitterBarWidth - MinimumRightColumnWidth);
        var safeWidth = Math.Max(MinimumLeftColumnWidth, Math.Min(requestedWidth, maxLeftWidth));
        _leftColumnWidth = safeWidth;
        _lastExpandedLeftColumnWidth = safeWidth;
        _layout.ColumnStyles[0].Width = safeWidth;
    }

    private void AttachSplitterEvents()
    {
        _splitterBar.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _isDraggingSplitter = true;
            _splitterDragOffset = e.X;
            _splitterDragMoved = false;
            _splitterBar.Capture = true;
        };

        _splitterBar.MouseMove += (_, e) =>
        {
            if (!_isDraggingSplitter || IsCollapsed)
            {
                return;
            }

            if (Math.Abs(e.X - _splitterDragOffset) > 2)
            {
                _splitterDragMoved = true;
            }

            var proposedWidth = _leftColumnWidth + e.X - _splitterDragOffset;
            SetLeftColumnWidth(proposedWidth);
        };

        _splitterBar.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && !_splitterDragMoved)
            {
                Toggle();
            }

            _isDraggingSplitter = false;
            _splitterDragMoved = false;
            _splitterBar.Capture = false;
        };

        _splitterBar.MouseCaptureChanged += (_, _) =>
        {
            _isDraggingSplitter = false;
            _splitterDragMoved = false;
        };
    }
}
