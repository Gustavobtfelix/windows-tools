using WindowsTools.Localization;

namespace WindowsTools;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Lang.Use(Settings.Load().Language);

        using var mutex = new Mutex(true, @"Local\WindowsTools.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            MessageBox.Show(Lang.T.AlreadyRunning,
                TrayApp.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }
}
