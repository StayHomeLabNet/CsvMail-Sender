using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;

namespace CsvMailSender.Forms;

internal sealed class CsvWorkflowController
{
    private readonly Form _owner;
    private readonly CsvLoader _csvLoader = new();
    private readonly CsvSelectionService _csvSelectionService = new();
    private readonly ComboBox _delimiterComboBox;
    private readonly ComboBox _emailColumnComboBox;
    private readonly CheckBox _watchFolderCheckBox;
    private readonly CheckedListBox _csvFilesCheckList;
    private readonly Label _detectedDelimiterLabel;
    private readonly Label _rowCountLabel;
    private readonly Label _columnCountLabel;
    private readonly Func<AppSettings> _getSettings;
    private readonly Action<IReadOnlyList<string>> _updateTemplateColumnChoices;
    private readonly Action _updateAvailableTags;
    private readonly Action _selectMatchingCsvLoadProfile;

    private FileSystemWatcher? _csvFolderWatcher;
    private System.Windows.Forms.Timer? _csvFolderReloadTimer;
    private bool _isReloadingWatchedFolder;

    public CsvWorkflowController(
        Form owner,
        ComboBox delimiterComboBox,
        ComboBox emailColumnComboBox,
        CheckBox watchFolderCheckBox,
        CheckedListBox csvFilesCheckList,
        Label detectedDelimiterLabel,
        Label rowCountLabel,
        Label columnCountLabel,
        Func<AppSettings> getSettings,
        Action<IReadOnlyList<string>> updateTemplateColumnChoices,
        Action updateAvailableTags,
        Action selectMatchingCsvLoadProfile)
    {
        _owner = owner;
        _delimiterComboBox = delimiterComboBox;
        _emailColumnComboBox = emailColumnComboBox;
        _watchFolderCheckBox = watchFolderCheckBox;
        _csvFilesCheckList = csvFilesCheckList;
        _detectedDelimiterLabel = detectedDelimiterLabel;
        _rowCountLabel = rowCountLabel;
        _columnCountLabel = columnCountLabel;
        _getSettings = getSettings;
        _updateTemplateColumnChoices = updateTemplateColumnChoices;
        _updateAvailableTags = updateAvailableTags;
        _selectMatchingCsvLoadProfile = selectMatchingCsvLoadProfile;
    }

    public CsvDataSet? LoadedCsv { get; private set; }
    public CsvDataSet? CurrentCsv { get; private set; }

    public bool TryLoad(string filePath, bool clearOnFailure = true)
    {
        if (string.IsNullOrWhiteSpace(filePath) || (!File.Exists(filePath) && !Directory.Exists(filePath)))
        {
            if (clearOnFailure)
            {
                ClearLoadedCsvState();
            }

            return false;
        }

        try
        {
            var delimiterMode = (CsvDelimiterMode)(_delimiterComboBox.SelectedItem ?? CsvDelimiterMode.Auto);
            LoadedCsv = Directory.Exists(filePath)
                ? _csvLoader.LoadFolder(filePath, delimiterMode)
                : _csvLoader.Load(filePath, delimiterMode);
            PopulateCsvFileSelection(preserveExistingSelection: _isReloadingWatchedFolder);
            ApplySelectionFilter();
            UpdateFolderWatcher();
            _selectMatchingCsvLoadProfile();
            ShowFolderQualityCheckIfNeeded();
            ShowSingleFileWarningsIfNeeded();
            return true;
        }
        catch (Exception ex)
        {
            if (clearOnFailure)
            {
                ClearLoadedCsvState();
            }

            MessageBox.Show(_owner, ex.Message, LocalizationService.T("CSV Load Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    public void PopulateCsvFileSelection(bool preserveExistingSelection)
    {
        var filesBeforeReload = preserveExistingSelection
            ? _csvFilesCheckList.Items
                .OfType<CsvSourceFileItem>()
                .Select(item => item.FilePath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [];
        var selectedBeforeReload = preserveExistingSelection
            ? _csvFilesCheckList.CheckedItems
                .OfType<CsvSourceFileItem>()
                .Select(item => item.FilePath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [];

        _csvFilesCheckList.Items.Clear();
        UpdateFolderSourceControlsVisibility();

        if (LoadedCsv?.IsFolderSource != true)
        {
            _watchFolderCheckBox.Checked = false;
            return;
        }

        var selections = _csvSelectionService.BuildSourceFileSelections(
            LoadedCsv,
            filesBeforeReload,
            selectedBeforeReload,
            preserveExistingSelection);

        foreach (var selection in selections)
        {
            _csvFilesCheckList.Items.Add(new CsvSourceFileItem(selection.FilePath), selection.IsChecked);
        }
    }

    public void ApplySelectionFilter()
    {
        if (LoadedCsv is null)
        {
            CurrentCsv = null;
            UpdateSummary();
            return;
        }

        if (!LoadedCsv.IsFolderSource)
        {
            CurrentCsv = LoadedCsv;
            UpdateSummary();
            return;
        }

        var selectedFiles = _csvFilesCheckList.CheckedItems
            .OfType<CsvSourceFileItem>()
            .Select(item => item.FilePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        CurrentCsv = _csvSelectionService.ApplySourceFileSelection(LoadedCsv, selectedFiles);
        UpdateSummary();
    }

    public void UpdateSummary()
    {
        if (CurrentCsv is null)
        {
            _detectedDelimiterLabel.Text = string.Empty;
            _rowCountLabel.Text = string.Empty;
            _columnCountLabel.Text = string.Empty;
            _emailColumnComboBox.DataSource = null;
            _updateTemplateColumnChoices([]);
            _updateAvailableTags();
            return;
        }

        var selectedEmailColumn = Convert.ToString(_emailColumnComboBox.SelectedItem);
        var delimiterText = CurrentCsv.Delimiter == '*' ? LocalizationService.T("Mixed") : CurrentCsv.Delimiter.ToString();
        _detectedDelimiterLabel.Text = CurrentCsv.IsFolderSource
            ? $"{LocalizationService.T("Selected")} {LocalizationService.T("Files")}: {CurrentCsv.SourceFileCount} / {LocalizationService.T("Detected")}: {delimiterText} / {CurrentCsv.EncodingName}"
            : $"{LocalizationService.T("Detected")}: {delimiterText} / {CurrentCsv.EncodingName}";
        _rowCountLabel.Text = CurrentCsv.IsFolderSource
            ? $"{LocalizationService.T("Rows")}: {CurrentCsv.Rows.Count} from {CurrentCsv.SourceFileCount} selected files"
            : $"{LocalizationService.T("Rows")}: {CurrentCsv.Rows.Count}";
        _columnCountLabel.Text = $"{LocalizationService.T("Columns")}: {CurrentCsv.Headers.Length}";

        var emailColumnChoices = BuildEmailColumnChoices(CurrentCsv);
        _emailColumnComboBox.DataSource = emailColumnChoices;
        if (!string.IsNullOrWhiteSpace(selectedEmailColumn) && emailColumnChoices.Contains(selectedEmailColumn))
        {
            _emailColumnComboBox.SelectedItem = selectedEmailColumn;
        }
        else if (emailColumnChoices.Contains(_getSettings().EmailColumnName))
        {
            _emailColumnComboBox.SelectedItem = _getSettings().EmailColumnName;
        }
        else if (_emailColumnComboBox.Items.Count > 0)
        {
            _emailColumnComboBox.SelectedIndex = 0;
        }

        _updateTemplateColumnChoices(GetCsvHeaders());
        _updateAvailableTags();
    }

    public void UpdateFolderWatcher()
    {
        if (LoadedCsv?.IsFolderSource != true || !_watchFolderCheckBox.Checked || !Directory.Exists(LoadedCsv.FilePath))
        {
            StopFolderWatcher();
            return;
        }

        if (_csvFolderWatcher is not null &&
            string.Equals(_csvFolderWatcher.Path, LoadedCsv.FilePath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        StopFolderWatcher();
        _csvFolderReloadTimer = new System.Windows.Forms.Timer
        {
            Interval = 800
        };
        _csvFolderReloadTimer.Tick += (_, _) =>
        {
            _csvFolderReloadTimer.Stop();
            ReloadWatchedFolder();
        };

        _csvFolderWatcher = new FileSystemWatcher(LoadedCsv.FilePath, "*.csv")
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true
        };
        _csvFolderWatcher.Created += (_, _) => ScheduleWatchedFolderReload();
        _csvFolderWatcher.Deleted += (_, _) => ScheduleWatchedFolderReload();
        _csvFolderWatcher.Renamed += (_, _) => ScheduleWatchedFolderReload();
        _csvFolderWatcher.Changed += (_, _) => ScheduleWatchedFolderReload();
    }

    public void StopFolderWatcher()
    {
        if (_csvFolderWatcher is not null)
        {
            _csvFolderWatcher.EnableRaisingEvents = false;
            _csvFolderWatcher.Dispose();
            _csvFolderWatcher = null;
        }

        if (_csvFolderReloadTimer is not null)
        {
            _csvFolderReloadTimer.Stop();
            _csvFolderReloadTimer.Dispose();
            _csvFolderReloadTimer = null;
        }
    }

    public void Reset()
    {
        StopFolderWatcher();
        _watchFolderCheckBox.Checked = false;
        ClearLoadedCsvState();
    }

    public IReadOnlyList<string> GetCsvHeaders()
    {
        return CurrentCsv?.Headers ?? [];
    }

    public void UpdateFolderSourceControlsVisibility()
    {
        var visible = LoadedCsv?.IsFolderSource == true && _getSettings().UiMode == UiMode.Advanced;
        SetAssociatedRowVisible(_watchFolderCheckBox, visible);
        SetAssociatedRowVisible(_csvFilesCheckList, visible);
    }

    private static string[] BuildEmailColumnChoices(CsvDataSet dataSet)
    {
        var candidates = dataSet.Headers
            .Where(header => LooksLikeEmailColumnName(header) || ContainsEmailValues(dataSet, header))
            .ToArray();

        return candidates.Length > 0 ? candidates : dataSet.Headers;
    }

    private static void SetAssociatedRowVisible(Control control, bool visible)
    {
        var rowControl = control.Parent is TableLayoutPanel cell && cell.Parent is TableLayoutPanel
            ? cell
            : control;
        if (rowControl.Parent is not TableLayoutPanel layout)
        {
            control.Visible = visible;
            return;
        }

        var row = layout.GetRow(rowControl);
        foreach (Control sibling in layout.Controls)
        {
            if (layout.GetRow(sibling) == row)
            {
                sibling.Visible = visible;
            }
        }

        control.Visible = visible;
    }

    private static bool LooksLikeEmailColumnName(string header)
    {
        return header.Contains("mail", StringComparison.OrdinalIgnoreCase) ||
               header.Contains("email", StringComparison.OrdinalIgnoreCase) ||
               header.Contains("e-mail", StringComparison.OrdinalIgnoreCase) ||
               header.Contains("\u30e1\u30fc\u30eb", StringComparison.OrdinalIgnoreCase) ||
               header.Contains("\u30a2\u30c9\u30ec\u30b9", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsEmailValues(CsvDataSet dataSet, string header)
    {
        const int minimumValidEmailSamples = 1;
        return dataSet.Rows
            .Select(row => row.Values.TryGetValue(header, out var value) ? value : string.Empty)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Take(20)
            .Count(value => EmailValidator.IsValid(value.Trim())) >= minimumValidEmailSamples;
    }

    private void ShowFolderQualityCheckIfNeeded()
    {
        if (_isReloadingWatchedFolder || LoadedCsv?.IsFolderSource != true || LoadedCsv.FileQuality.Count == 0)
        {
            return;
        }

        using var form = new CsvFolderQualityCheckForm(
            LoadedCsv.FileQuality,
            Convert.ToString(_emailColumnComboBox.SelectedItem) ?? _getSettings().EmailColumnName);
        form.ShowDialog(_owner);
    }

    private void ShowSingleFileWarningsIfNeeded()
    {
        if (_isReloadingWatchedFolder || LoadedCsv?.IsFolderSource == true)
        {
            return;
        }

        var warnings = LoadedCsv?.FileQuality
            .SelectMany(file => file.Warnings)
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];
        if (warnings.Length == 0)
        {
            return;
        }

        MessageBox.Show(
            _owner,
            string.Join(Environment.NewLine, warnings),
            LocalizationService.T("CSV Load Warning"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private void ScheduleWatchedFolderReload()
    {
        if (!_owner.IsHandleCreated || _owner.IsDisposed)
        {
            return;
        }

        _owner.BeginInvoke((MethodInvoker)(() =>
        {
            if (_csvFolderReloadTimer is null)
            {
                return;
            }

            _csvFolderReloadTimer.Stop();
            _csvFolderReloadTimer.Start();
        }));
    }

    private void ReloadWatchedFolder()
    {
        if (LoadedCsv?.IsFolderSource != true || !Directory.Exists(LoadedCsv.FilePath))
        {
            return;
        }

        try
        {
            _isReloadingWatchedFolder = true;
            TryLoad(LoadedCsv.FilePath, clearOnFailure: false);
        }
        finally
        {
            _isReloadingWatchedFolder = false;
        }
    }

    private void ClearLoadedCsvState()
    {
        StopFolderWatcher();
        LoadedCsv = null;
        CurrentCsv = null;
        _csvFilesCheckList.Items.Clear();
        UpdateFolderSourceControlsVisibility();
        UpdateSummary();
    }

    private sealed class CsvSourceFileItem
    {
        public CsvSourceFileItem(string filePath)
        {
            FilePath = filePath;
        }

        public string FilePath { get; }

        public override string ToString()
        {
            return Path.GetFileName(FilePath);
        }
    }
}
