namespace WindowsTools;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\WindowsTools.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            MessageBox.Show("O Windows Tools já está em execução (veja o ícone na bandeja).",
                "Windows Tools", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }
}
