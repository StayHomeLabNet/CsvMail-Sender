using CsvMailSender.Models;
using CsvMailSender.Services;
using CsvMailSender.Utils;
using System.Reflection;

namespace CsvMailSender.Forms;

internal static class MainFormMenuBuilder
{
    public static MenuStrip Build(MainFormMenuParts parts)
    {
        var menuStrip = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("File");
        fileMenu.DropDownItems.Add("Export Settings...", null, (_, _) => parts.ExportSettings());
        fileMenu.DropDownItems.Add("Import Settings...", null, (_, _) => parts.ImportSettings());
        fileMenu.DropDownItems.Add("Open Settings File Location", null, (_, _) => OpenSettingsFileLocation());
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("Exit", null, (_, _) => parts.CloseForm());

        var viewMenu = new ToolStripMenuItem("View");
        var toggleLeftPanelMenuItem = new ToolStripMenuItem("Hide Left Panel")
        {
            ShortcutKeys = Keys.Control | Keys.H,
            ShowShortcutKeys = true
        };
        toggleLeftPanelMenuItem.Click += (_, _) => parts.ToggleLeftPanel();
        parts.SetToggleLeftPanelMenuItem(toggleLeftPanelMenuItem);
        viewMenu.DropDownItems.Add(toggleLeftPanelMenuItem);
        var uiModeMenu = new ToolStripMenuItem("UI Mode");
        var basicUiModeMenuItem = new ToolStripMenuItem("Basic");
        var advancedUiModeMenuItem = new ToolStripMenuItem("Advanced");
        basicUiModeMenuItem.Click += (_, _) => parts.ChangeUiMode(UiMode.Basic);
        advancedUiModeMenuItem.Click += (_, _) => parts.ChangeUiMode(UiMode.Advanced);
        parts.SetBasicUiModeMenuItem(basicUiModeMenuItem);
        parts.SetAdvancedUiModeMenuItem(advancedUiModeMenuItem);
        uiModeMenu.DropDownItems.Add(basicUiModeMenuItem);
        uiModeMenu.DropDownItems.Add(advancedUiModeMenuItem);
        viewMenu.DropDownItems.Add(uiModeMenu);
        viewMenu.DropDownItems.Add("Send History", null, (_, _) => parts.OpenSendHistory());

        var settingsMenu = new ToolStripMenuItem("Settings");
        settingsMenu.DropDownItems.Add("SMTP Settings", null, (_, _) => parts.OpenSmtpSettings());
        settingsMenu.DropDownItems.Add("Send Log Settings", null, (_, _) => parts.OpenSendLogSettings());
        var languageMenu = new ToolStripMenuItem("Language");
        var englishLanguageMenuItem = new ToolStripMenuItem("English");
        var japaneseLanguageMenuItem = new ToolStripMenuItem("Japanese");
        englishLanguageMenuItem.Click += (_, _) => parts.ChangeLanguage(AppLanguage.English);
        japaneseLanguageMenuItem.Click += (_, _) => parts.ChangeLanguage(AppLanguage.Japanese);
        parts.SetEnglishLanguageMenuItem(englishLanguageMenuItem);
        parts.SetJapaneseLanguageMenuItem(japaneseLanguageMenuItem);
        languageMenu.DropDownItems.Add(englishLanguageMenuItem);
        languageMenu.DropDownItems.Add(japaneseLanguageMenuItem);
        settingsMenu.DropDownItems.Add(languageMenu);

        var helpMenu = new ToolStripMenuItem("Help");
        helpMenu.DropDownItems.Add("Check for Updates...", null, (_, _) => parts.OpenUpdates());
        helpMenu.DropDownItems.Add(new ToolStripSeparator());
        helpMenu.DropDownItems.Add("About", null, (_, _) => MessageBox.Show($"CsvMail Sender {GetAppVersion()}"));

        menuStrip.Items.Add(fileMenu);
        menuStrip.Items.Add(viewMenu);
        menuStrip.Items.Add(settingsMenu);
        menuStrip.Items.Add(helpMenu);
        return menuStrip;
    }

    private static string GetAppVersion()
    {
        return Assembly
            .GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion ?? "v1.0.0";
    }

    private static void OpenSettingsFileLocation()
    {
        Directory.CreateDirectory(AppPaths.AppDataDirectory);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = AppPaths.AppDataDirectory,
            UseShellExecute = true
        });
    }
}

internal sealed record MainFormMenuParts(
    Action ExportSettings,
    Action ImportSettings,
    Action CloseForm,
    Action ToggleLeftPanel,
    Action OpenSendHistory,
    Action OpenSmtpSettings,
    Action OpenSendLogSettings,
    Action OpenUpdates,
    Action<UiMode> ChangeUiMode,
    Action<AppLanguage> ChangeLanguage,
    Action<ToolStripMenuItem> SetToggleLeftPanelMenuItem,
    Action<ToolStripMenuItem> SetBasicUiModeMenuItem,
    Action<ToolStripMenuItem> SetAdvancedUiModeMenuItem,
    Action<ToolStripMenuItem> SetEnglishLanguageMenuItem,
    Action<ToolStripMenuItem> SetJapaneseLanguageMenuItem);
