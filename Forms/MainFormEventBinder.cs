using CsvMailSender.Controls;
using CsvMailSender.Models;

namespace CsvMailSender.Forms;

internal static class MainFormEventBinder
{
    public static void Bind(MainFormEventBindingParts parts)
    {
        parts.SaveCsvProfileButton.Click += (_, _) => parts.CsvLoadProfiles.Save();
        parts.DeleteCsvProfileButton.Click += (_, _) => parts.CsvLoadProfiles.DeleteSelected();
        parts.BrowseCsvButton.Click += (_, _) => parts.BrowseCsv();
        parts.BrowseCsvFolderButton.Click += (_, _) => parts.BrowseCsvFolder();
        parts.NewTemplateButton.Click += (_, _) =>
        {
            parts.SaveTemplateDraftIfNeeded();
            parts.TemplateWorkflow.StartNewTemplate();
        };
        parts.SaveTemplateButton.Click += (_, _) => parts.TemplateWorkflow.SaveTemplateFromEditor();
        parts.DuplicateTemplateButton.Click += (_, _) => parts.DuplicateTemplateFromEditor();
        parts.DeleteTemplateButton.Click += (_, _) => parts.TemplateWorkflow.DeleteCurrentTemplate();
        parts.TemplateHistoryButton.Click += (_, _) => parts.TemplateWorkflow.OpenTemplateHistory();
        parts.AddAttachmentButton.Click += (_, _) => parts.AddCommonAttachments();
        parts.RemoveAttachmentButton.Click += (_, _) => parts.RemoveSelectedCommonAttachment();
        parts.ClearAttachmentsButton.Click += (_, _) => parts.ClearCommonAttachments();
        parts.ToggleTemplateDetailsButton.Click += (_, _) => parts.ToggleTemplateDetails();

        parts.DelimiterComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (parts.IsHandleCreated() && !parts.CsvLoadProfiles.IsApplyingProfile)
            {
                parts.CsvWorkflow.TryLoad(parts.CsvPathTextBox.Text.Trim());
                parts.SaveSettings();
            }
        };
        parts.CsvLoadProfileComboBox.SelectedIndexChanged += (_, _) => parts.CsvLoadProfiles.ApplySelected();

        parts.TemplateComboBox.SelectedIndexChanged += (_, _) =>
        {
            parts.SaveTemplateDraftIfNeeded();
            parts.TemplateWorkflow.LoadSelectedTemplateIntoEditor();
        };

        BindTagInsertionFocus(parts);
        BindTemplateDraftState(parts);
        BindPreviewAndSendButtons(parts);
    }

    private static void BindTagInsertionFocus(MainFormEventBindingParts parts)
    {
        parts.TemplateComboBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.TemplateNameTextBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.TemplateNameTextBox.Leave += (_, _) => parts.SaveTemplateDraftIfNeeded();
        parts.TemplateCcTextBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.TemplateCcTextBox.Leave += (_, _) => parts.SaveTemplateDraftIfNeeded();
        parts.TemplateBccTextBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.TemplateBccTextBox.Leave += (_, _) => parts.SaveTemplateDraftIfNeeded();
        parts.RequiredTagsTextBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.RequiredTagsTextBox.Leave += (_, _) => parts.SaveTemplateDraftIfNeeded();
        parts.TemplateSubjectTextBox.Enter += (_, _) =>
        {
            parts.TagInsertion.SetBodyEditingState(false);
            parts.TagInsertion.CaptureSubjectSelection(isEditing: true);
        };
        parts.TemplateSubjectTextBox.Leave += (_, _) =>
        {
            parts.TagInsertion.CaptureSubjectSelection(isEditing: false);
            parts.SaveTemplateDraftIfNeeded();
        };
        parts.TemplateSubjectTextBox.MouseUp += (_, _) => parts.TagInsertion.CaptureSubjectSelection(isEditing: true);
        parts.TemplateSubjectTextBox.KeyUp += (_, _) => parts.TagInsertion.CaptureSubjectSelection(isEditing: true);
        parts.TemplateSubjectTextBox.KeyUp += (_, e) => parts.TagInsertion.UpdateAutoComplete(parts.TemplateSubjectTextBox, e.KeyCode);
        parts.CsvPathTextBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.DelimiterComboBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.EmailColumnComboBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.SendIntervalControl.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.MaxPerMinuteControl.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.SameDomainWaitControl.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.OnErrorComboBox.Enter += (_, _) => parts.TagInsertion.SetBodyEditingState(false);
        parts.WatchCsvFolderCheckBox.CheckedChanged += (_, _) => parts.CsvWorkflow.UpdateFolderWatcher();
        parts.CsvFilesCheckList.ItemCheck += (_, _) => parts.BeginInvoke(parts.CsvWorkflow.ApplySelectionFilter);
        parts.TemplateBodyTextBox.Enter += (_, _) => parts.TagInsertion.CaptureBodySelection(isEditing: true);
        parts.TemplateBodyTextBox.Leave += (_, _) =>
        {
            parts.TagInsertion.CaptureBodySelection(isEditing: false);
            parts.SaveTemplateDraftIfNeeded();
        };
        parts.TemplateBodyTextBox.MouseUp += (_, _) => parts.TagInsertion.CaptureBodySelection(isEditing: true);
        parts.TemplateBodyTextBox.KeyUp += (_, _) => parts.TagInsertion.CaptureBodySelection(isEditing: true);
        parts.TemplateBodyTextBox.KeyUp += (_, e) => parts.TagInsertion.UpdateAutoComplete(parts.TemplateBodyTextBox, e.KeyCode);
        parts.TemplateBodyTextBox.TextChanged += (_, _) =>
        {
            if (parts.TemplateBodyTextBox.Focused)
            {
                parts.TagInsertion.CaptureBodySelection(isEditing: true);
            }
        };
        parts.TemplateSubjectTextBox.TextChanged += (_, _) =>
        {
            if (parts.TemplateSubjectTextBox.Focused)
            {
                parts.TagInsertion.CaptureSubjectSelection(isEditing: true);
            }
        };
        parts.TemplateSubjectTextBox.LostFocus += (_, _) => parts.TagInsertion.HideAutoCompleteIfNeeded();
        parts.TemplateBodyTextBox.LostFocus += (_, _) => parts.TagInsertion.HideAutoCompleteIfNeeded();
    }

    private static void BindTemplateDraftState(MainFormEventBindingParts parts)
    {
        parts.TemplateNameTextBox.TextChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.TemplateCcTextBox.TextChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.TemplateBccTextBox.TextChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.RequiredTagsTextBox.TextChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.TemplateSubjectTextBox.TextChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.TemplateBodyTextBox.TextChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.TemplateCcTextBox.TextChanged += (_, _) => parts.UpdateAvailableTags();
        parts.TemplateBccTextBox.TextChanged += (_, _) => parts.UpdateAvailableTags();
        parts.TemplateSubjectTextBox.TextChanged += (_, _) => parts.UpdateAvailableTags();
        parts.TemplateBodyTextBox.TextChanged += (_, _) => parts.UpdateAvailableTags();
        parts.TemplateBodyFormatComboBox.SelectedIndexChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.CcColumnComboBox.SelectedIndexChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.BccColumnComboBox.SelectedIndexChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.AttachmentColumnComboBox.SelectedIndexChanged += (_, _) => parts.MarkTemplateDraftDirty();
        parts.CcColumnComboBox.SelectedIndexChanged += (_, _) => parts.UpdateAvailableTags();
        parts.BccColumnComboBox.SelectedIndexChanged += (_, _) => parts.UpdateAvailableTags();
        parts.AttachmentColumnComboBox.SelectedIndexChanged += (_, _) => parts.UpdateAvailableTags();
        parts.TagSearchTextBox.TextChanged += (_, _) => parts.UpdateAvailableTags();
    }

    private static void BindPreviewAndSendButtons(MainFormEventBindingParts parts)
    {
        parts.CsvPreviewButton.Click += (_, _) =>
        {
            if (parts.EnsureCsvLoaded())
            {
                parts.OpenCsvPreview();
            }
        };

        parts.MailPreviewButton.Click += (_, _) => parts.SendWorkflow.OpenMailPreview();
        parts.PreflightCheckButton.Click += (_, _) => parts.SendWorkflow.OpenPreflightCheck();
        parts.StartSendButton.Click += (_, _) => parts.SendWorkflow.OpenMailPreview();
    }
}

internal sealed record MainFormEventBindingParts(
    Button SaveCsvProfileButton,
    Button DeleteCsvProfileButton,
    Button BrowseCsvButton,
    Button BrowseCsvFolderButton,
    Button NewTemplateButton,
    Button SaveTemplateButton,
    Button DuplicateTemplateButton,
    Button DeleteTemplateButton,
    Button TemplateHistoryButton,
    Button AddAttachmentButton,
    Button RemoveAttachmentButton,
    Button ClearAttachmentsButton,
    Button ToggleTemplateDetailsButton,
    Button CsvPreviewButton,
    Button MailPreviewButton,
    Button PreflightCheckButton,
    Button StartSendButton,
    FixedHeightComboBox CsvLoadProfileComboBox,
    TextBox CsvPathTextBox,
    FixedHeightComboBox DelimiterComboBox,
    FixedHeightComboBox EmailColumnComboBox,
    CheckBox WatchCsvFolderCheckBox,
    CheckedListBox CsvFilesCheckList,
    Control SendIntervalControl,
    Control MaxPerMinuteControl,
    Control SameDomainWaitControl,
    FixedHeightComboBox OnErrorComboBox,
    FixedHeightComboBox TemplateComboBox,
    TextBox TemplateNameTextBox,
    TextBox TemplateSubjectTextBox,
    TextBox TemplateCcTextBox,
    FixedHeightComboBox CcColumnComboBox,
    TextBox TemplateBccTextBox,
    FixedHeightComboBox BccColumnComboBox,
    FixedHeightComboBox TemplateBodyFormatComboBox,
    TextBox RequiredTagsTextBox,
    FixedHeightComboBox AttachmentColumnComboBox,
    TextBox TemplateBodyTextBox,
    TextBox TagSearchTextBox,
    CsvLoadProfileController CsvLoadProfiles,
    CsvWorkflowController CsvWorkflow,
    TemplateWorkflowController TemplateWorkflow,
    TemplateTagInsertionController TagInsertion,
    SendWorkflowController SendWorkflow,
    Func<bool> IsHandleCreated,
    Action<Action> BeginInvoke,
    Action BrowseCsv,
    Action BrowseCsvFolder,
    Action SaveSettings,
    Action SaveTemplateDraftIfNeeded,
    Action DuplicateTemplateFromEditor,
    Action AddCommonAttachments,
    Action RemoveSelectedCommonAttachment,
    Action ClearCommonAttachments,
    Action ToggleTemplateDetails,
    Action MarkTemplateDraftDirty,
    Action UpdateAvailableTags,
    Func<bool> EnsureCsvLoaded,
    Action OpenCsvPreview);
