using System.Diagnostics;
using static WindowsTools.Native;

namespace WindowsTools.Tests.Helpers;

/// <summary>
/// Abre o TestTarget.exe (outro processo) com uma janela de título único e devolve o hwnd.
/// O app ignora janelas do próprio processo, por isso o alvo precisa ser um processo separado.
/// </summary>
public sealed class TargetWindow : IDisposable
{
    public enum Kind { WinForms, Wpf }

    private readonly Process _process;

    public IntPtr Handle { get; }
    public string Title { get; }

    private TargetWindow(Process process, IntPtr handle, string title)
    {
        _process = process;
        Handle = handle;
        Title = title;
    }

    public static TargetWindow Open(Kind kind, int x = 200, int y = 200, int width = 420, int height = 320)
    {
        string title = $"WindowsTools-Test-{Guid.NewGuid():N}";
        string exe = Path.Combine(AppContext.BaseDirectory, "TestTarget.exe");
        if (!File.Exists(exe)) throw new FileNotFoundException("TestTarget.exe não foi copiado para a pasta dos testes.", exe);

        var psi = new ProcessStartInfo(exe)
        {
            ArgumentList = { title, kind == Kind.Wpf ? "wpf" : "winforms", $"{x}", $"{y}", $"{width}", $"{height}" },
            UseShellExecute = false,
        };
        var process = Process.Start(psi)!;

        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < TimeSpan.FromSeconds(15))
        {
            IntPtr h = FindWindowByTitle(title);
            if (h != IntPtr.Zero && IsWindowVisible(h))
            {
                Thread.Sleep(200); // deixa a janela terminar de se posicionar
                return new TargetWindow(process, h, title);
            }
            Thread.Sleep(50);
        }
        process.Kill();
        throw new TimeoutException($"A janela de teste ({kind}) não apareceu.");
    }

    public Rectangle Rect
    {
        get
        {
            GetWindowRect(Handle, out var r);
            return r.ToRectangle();
        }
    }

    public void Dispose()
    {
        try
        {
            if (!_process.HasExited) _process.Kill();
            _process.WaitForExit(5000);
        }
        catch (InvalidOperationException) { }
        _process.Dispose();
    }

    private static IntPtr FindWindowByTitle(string title)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, _) =>
        {
            if (GetWindowText(h) == title) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }
}
