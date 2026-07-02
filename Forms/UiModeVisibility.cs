using CsvMailSender.Models;

namespace CsvMailSender.Forms;

internal static class UiModeVisibility
{
    private const string AdvancedOnlyTag = "AdvancedOnly";
    private const string TemplateDetailsOnlyTag = "TemplateDetailsOnly";

    public static void MarkAdvanced(params Control[] controls)
    {
        foreach (var control in controls)
        {
            AddTag(control, AdvancedOnlyTag);
        }
    }

    public static void MarkAdvancedTemplateDetails(params Control[] controls)
    {
        foreach (var control in controls)
        {
            AddTag(control, AdvancedOnlyTag);
            AddTag(control, TemplateDetailsOnlyTag);
        }
    }

    public static void Apply(Control root, UiMode uiMode)
    {
        ApplyToControl(root, uiMode == UiMode.Advanced);
    }

    public static void ApplyTemplateDetails(Control root, bool showTemplateDetails)
    {
        ApplyTemplateDetailsToControl(root, showTemplateDetails);
    }

    private static void ApplyToControl(Control control, bool showAdvanced)
    {
        if (HasTag(control, AdvancedOnlyTag) && !HasTag(control, TemplateDetailsOnlyTag))
        {
            SetVisibleIfChanged(control, showAdvanced);
        }

        foreach (Control child in control.Controls)
        {
            ApplyToControl(child, showAdvanced);
        }
    }

    private static void ApplyTemplateDetailsToControl(Control control, bool showTemplateDetails)
    {
        if (HasTag(control, TemplateDetailsOnlyTag))
        {
            SetVisibleIfChanged(control, showTemplateDetails);
        }

        foreach (Control child in control.Controls)
        {
            ApplyTemplateDetailsToControl(child, showTemplateDetails);
        }
    }

    private static void AddTag(Control control, string tag)
    {
        var current = control.Tag as string;
        if (string.IsNullOrWhiteSpace(current))
        {
            control.Tag = tag;
            return;
        }

        if (!HasToken(current, tag))
        {
            control.Tag = $"{current};{tag}";
        }
    }

    private static bool HasTag(Control control, string tag)
    {
        return control.Tag is string current && HasToken(current, tag);
    }

    private static bool HasToken(string current, string tag)
    {
        return current
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(token => string.Equals(token, tag, StringComparison.Ordinal));
    }

    private static void SetVisibleIfChanged(Control control, bool visible)
    {
        if (control.Visible != visible)
        {
            control.Visible = visible;
        }
    }
}
