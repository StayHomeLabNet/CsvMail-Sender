using CsvMailSender.Forms;
using CsvMailSender.Services;
using System.Text;

namespace CsvMailSender;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => ShowUnhandledError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                LogUnhandledError(ex);
            }
        };

        var settingsStore = new SettingsStore();
        LocalizationService.SetLanguage(settingsStore.Load().Language);
        var templateStore = new TemplateStore();

        using var startupProgress = new StartupProgressForm();
        startupProgress.Show();
        startupProgress.SetMessage("Preparing main window...");
        Application.DoEvents();

        var mainForm = new MainForm(settingsStore, templateStore);
        mainForm.Shown += (_, _) =>
        {
            startupProgress.Close();
            startupProgress.Dispose();
        };

        Application.Run(mainForm);
    }

    private static void ShowUnhandledError(Exception ex)
    {
        LogUnhandledError(ex);
        MessageBox.Show(ex.Message, "Unhandled Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static void LogUnhandledError(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(CsvMailSender.Utils.AppPaths.AppDataDirectory);
            var logPath = Path.Combine(CsvMailSender.Utils.AppPaths.AppDataDirectory, "startup-error.log");
            File.AppendAllText(
                logPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\r\n{ex}\r\n\r\n",
                Encoding.UTF8);
        }
        catch
        {
            // Last-resort diagnostics should not raise another exception.
        }
    }
}
