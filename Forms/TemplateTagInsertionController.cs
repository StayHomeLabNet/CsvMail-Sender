using System.Runtime.InteropServices;

namespace CsvMailSender.Forms;

internal sealed class TemplateTagInsertionController : IDisposable
{
    private const int EmGetFirstVisibleLine = 0x00CE;
    private const int EmLineScroll = 0x00B6;

    private readonly TextBox _subjectTextBox;
    private readonly TextBox _bodyTextBox;
    private readonly Func<IReadOnlyList<string>> _getCsvHeaders;
    private readonly ContextMenuStrip _autoCompleteMenu = new();

    private TagInsertTarget _activeTarget = TagInsertTarget.Body;
    private bool _isApplyingAutoComplete;
    private bool _disposed;
    private int _subjectSelectionStart;
    private int _subjectSelectionLength;
    private int _bodySelectionStart;
    private int _bodySelectionLength;

    public TemplateTagInsertionController(TextBox subjectTextBox, TextBox bodyTextBox, Func<IReadOnlyList<string>> getCsvHeaders)
    {
        _subjectTextBox = subjectTextBox;
        _bodyTextBox = bodyTextBox;
        _getCsvHeaders = getCsvHeaders;
    }

    private enum TagInsertTarget
    {
        Subject,
        Body
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ClearAutoCompleteItems();
        _autoCompleteMenu.Dispose();
    }

    public void SetBodyEditingState(bool isEditing)
    {
        if (isEditing)
        {
            _activeTarget = TagInsertTarget.Body;
        }
    }

    public void CaptureBodySelection(bool isEditing)
    {
        SetBodyEditingState(isEditing);
        _bodySelectionStart = _bodyTextBox.SelectionStart;
        _bodySelectionLength = _bodyTextBox.SelectionLength;
    }

    public void CaptureSubjectSelection(bool isEditing)
    {
        _subjectSelectionStart = _subjectTextBox.SelectionStart;
        _subjectSelectionLength = _subjectTextBox.SelectionLength;
        if (isEditing)
        {
            _activeTarget = TagInsertTarget.Subject;
        }
    }

    public void UpdateAutoComplete(TextBox textBox, Keys keyCode)
    {
        if (_isApplyingAutoComplete || _disposed)
        {
            return;
        }

        var headers = _getCsvHeaders();
        if (headers.Count == 0)
        {
            _autoCompleteMenu.Close();
            return;
        }

        if (keyCode == Keys.Escape)
        {
            _autoCompleteMenu.Close();
            return;
        }

        var selectionStart = textBox.SelectionStart;
        if (selectionStart < 2)
        {
            _autoCompleteMenu.Close();
            return;
        }

        var textBeforeCaret = textBox.Text[..selectionStart];
        var startIndex = textBeforeCaret.LastIndexOf("[[", StringComparison.Ordinal);
        if (startIndex < 0)
        {
            _autoCompleteMenu.Close();
            return;
        }

        var token = textBeforeCaret[startIndex..];
        if (token.Contains("]]", StringComparison.Ordinal))
        {
            _autoCompleteMenu.Close();
            return;
        }

        var filter = token[2..];
        var matches = headers
            .Where(header => header.Contains(filter, StringComparison.CurrentCultureIgnoreCase))
            .Take(8)
            .ToArray();

        if (matches.Length == 0)
        {
            _autoCompleteMenu.Close();
            return;
        }

        ClearAutoCompleteItems();
        foreach (var header in matches)
        {
            var item = new ToolStripMenuItem($"[[{header}]]");
            item.Click += (_, _) => ApplyAutoComplete(textBox, startIndex, selectionStart, header);
            _autoCompleteMenu.Items.Add(item);
        }

        var caretPoint = textBox.GetPositionFromCharIndex(selectionStart);
        caretPoint.Y += (int)Math.Ceiling(textBox.Font.GetHeight()) + 8;
        _autoCompleteMenu.Show(textBox, caretPoint);
    }

    public void HideAutoCompleteIfNeeded()
    {
        if (!_disposed && !_autoCompleteMenu.ContainsFocus)
        {
            _autoCompleteMenu.Close();
        }
    }

    public void InsertAtCurrentCursor(string tag)
    {
        if (_activeTarget == TagInsertTarget.Subject)
        {
            InsertIntoSubject(tag);
            return;
        }

        InsertIntoBody(tag);
    }

    private void ClearAutoCompleteItems()
    {
        var existingItems = _autoCompleteMenu.Items.Cast<ToolStripItem>().ToArray();
        _autoCompleteMenu.Items.Clear();
        foreach (var item in existingItems)
        {
            item.Dispose();
        }
    }

    private void ApplyAutoComplete(TextBox textBox, int startIndex, int selectionStart, string header)
    {
        _isApplyingAutoComplete = true;
        try
        {
            var insertText = $"[[{header}]]";
            var firstVisibleLine = textBox.Multiline ? GetFirstVisibleLine(textBox) : 0;
            textBox.Select(startIndex, selectionStart - startIndex);
            textBox.SelectedText = insertText;
            textBox.Focus();
            textBox.SelectionStart = startIndex + insertText.Length;
            textBox.SelectionLength = 0;
            if (textBox.Multiline)
            {
                RestoreFirstVisibleLine(textBox, firstVisibleLine);
            }

            if (ReferenceEquals(textBox, _subjectTextBox))
            {
                CaptureSubjectSelection(isEditing: true);
            }
            else if (ReferenceEquals(textBox, _bodyTextBox))
            {
                CaptureBodySelection(isEditing: true);
            }
        }
        finally
        {
            _isApplyingAutoComplete = false;
            _autoCompleteMenu.Close();
        }
    }

    private void InsertIntoBody(string tag)
    {
        var selectionStart = Math.Max(0, Math.Min(_bodySelectionStart, _bodyTextBox.TextLength));
        var selectionLength = Math.Max(0, Math.Min(_bodySelectionLength, _bodyTextBox.TextLength - selectionStart));

        _bodyTextBox.Text = _bodyTextBox.Text.Remove(selectionStart, selectionLength).Insert(selectionStart, tag);
        _bodyTextBox.Focus();
        _bodyTextBox.SelectionStart = selectionStart + tag.Length;
        _bodyTextBox.SelectionLength = 0;
        CaptureBodySelection(isEditing: true);
    }

    private void InsertIntoSubject(string tag)
    {
        var selectionStart = Math.Max(0, Math.Min(_subjectSelectionStart, _subjectTextBox.TextLength));
        var selectionLength = Math.Max(0, Math.Min(_subjectSelectionLength, _subjectTextBox.TextLength - selectionStart));

        _subjectTextBox.Text = _subjectTextBox.Text.Remove(selectionStart, selectionLength).Insert(selectionStart, tag);
        _subjectTextBox.Focus();
        _subjectTextBox.SelectionStart = selectionStart + tag.Length;
        _subjectTextBox.SelectionLength = 0;
        CaptureSubjectSelection(isEditing: true);
    }

    private static int GetFirstVisibleLine(TextBox textBox)
    {
        return SendMessage(textBox.Handle, EmGetFirstVisibleLine, IntPtr.Zero, IntPtr.Zero).ToInt32();
    }

    private static void RestoreFirstVisibleLine(TextBox textBox, int firstVisibleLine)
    {
        var currentFirstVisibleLine = GetFirstVisibleLine(textBox);
        var delta = firstVisibleLine - currentFirstVisibleLine;
        if (delta != 0)
        {
            SendMessage(textBox.Handle, EmLineScroll, IntPtr.Zero, (IntPtr)delta);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
