using System;
using System.IO;
using System.Windows.Forms;

namespace TeamsLightSync;
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TeamsLightSync", "errors.log");
        void Log(Exception ex)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(logPath)!); File.AppendAllText(logPath, $"[{DateTimeOffset.Now}] {ex}\n\n"); }
            catch { /* Logging must not crash the app. */ }
        }
        Application.ThreadException += (_, e) => Log(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) Log(ex); };
        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            Log(ex);
            MessageBox.Show($"Startup failed. See {logPath}\n\n{ex.Message}", "TeamsLightSync", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
