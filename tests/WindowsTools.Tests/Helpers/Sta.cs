using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace WindowsTools.Tests.Helpers;

/// <summary>Roda código de UI (Forms) numa thread STA, como no app.</summary>
public static class Sta
{
    public static void Run(Action action)
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ExceptionDispatchInfo.Capture(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }

    /// <summary>Processa mensagens da janela durante um tempo (equivale a esperar com o app rodando).</summary>
    public static void Pump(int milliseconds)
    {
        var end = Environment.TickCount64 + milliseconds;
        while (Environment.TickCount64 < end)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}

internal static class TestSetup
{
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    /// <summary>Mesmo modo de DPI do app (PerMonitorV2), para as coordenadas baterem.</summary>
    [ModuleInitializer]
    internal static void Init() => SetProcessDpiAwarenessContext(new IntPtr(-4));
}
