using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using WindowsTools;
using static WindowsTools.Native;

namespace DemoRecorder;

/// <summary>
/// Captures frames of the stage area. Before every frame it checks that no window from another
/// program is over the area: if one is, recording stops, so nothing private reaches the GIF.
/// </summary>
internal sealed class Recorder : IDisposable
{
    public const int Fps = 12;
    private const int FrameMs = 1000 / Fps;

    [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr hWnd);
    private const uint GW_HWNDNEXT = 2;

    private readonly Stage _stage;
    private readonly List<Process> _targets = new();
    private string _dir = "";
    private int _frame;

    public Overlay Overlay { get; } = new();
    public Rectangle Area => _stage.Bounds;

    public Recorder(Stage stage) => _stage = stage;

    public void Begin(string directory)
    {
        _dir = directory;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
        Directory.CreateDirectory(_dir);
        _frame = 0;
        Overlay.Cursor = null;
        Overlay.Keys = [];
        Overlay.MouseDown = false;
        _stage.Highlight(-1);
        BringToTop(_stage.Handle);
    }

    // ---------- Target windows ----------

    /// <summary>Opens a TestTarget window at a position relative to the stage and returns its handle.</summary>
    public IntPtr Open(string title, string body, Rectangle relative, bool wpf = false, bool dark = true)
    {
        var abs = new Rectangle(Area.X + relative.X, Area.Y + relative.Y, relative.Width, relative.Height);
        var psi = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "TestTarget.exe"))
        {
            ArgumentList =
            {
                title, wpf ? "wpf" : "winforms", $"{abs.X}", $"{abs.Y}", $"{abs.Width}", $"{abs.Height}",
                body, dark ? "dark" : "light",
            },
            UseShellExecute = false,
        };
        var p = Process.Start(psi)!;
        _targets.Add(p);

        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 15000)
        {
            p.Refresh();
            if (p.MainWindowHandle != IntPtr.Zero && IsWindowVisible(p.MainWindowHandle))
            {
                Thread.Sleep(300);
                BringToTop(p.MainWindowHandle);
                return p.MainWindowHandle;
            }
            Thread.Sleep(50);
        }
        throw new TimeoutException("TestTarget window did not appear.");
    }

    public void CloseTargets()
    {
        foreach (var p in _targets)
        {
            try { if (!p.HasExited) p.Kill(); p.WaitForExit(3000); } catch (InvalidOperationException) { }
            p.Dispose();
        }
        _targets.Clear();
    }

    /// <summary>Raises a window to the top of its band without activating it (stands in for a click).</summary>
    public static void BringToTop(IntPtr h) =>
        SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

    // ---------- Frames ----------

    /// <summary>Records for <paramref name="ms"/> milliseconds without changing anything.</summary>
    public Task Hold(int ms) => Animate(ms, _ => { });

    /// <summary>Records <paramref name="ms"/> milliseconds, calling <paramref name="step"/> with progress 0..1 before each frame.</summary>
    public async Task Animate(int ms, Action<double> step)
    {
        int frames = Math.Max(1, ms / FrameMs);
        for (int i = 1; i <= frames; i++)
        {
            long start = Environment.TickCount64;
            step(Ease(i / (double)frames));
            Application.DoEvents();
            Capture();
            int wait = FrameMs - (int)(Environment.TickCount64 - start);
            await Task.Delay(Math.Max(1, wait));
        }
    }

    /// <summary>Moves the fake cursor (stage coordinates) over <paramref name="ms"/>.</summary>
    public Task MoveCursor(Point to, int ms, Action<double>? alongside = null)
    {
        var from = Overlay.Cursor ?? to;
        return Animate(ms, t =>
        {
            Overlay.Cursor = new Point((int)(from.X + (to.X - from.X) * t), (int)(from.Y + (to.Y - from.Y) * t));
            alongside?.Invoke(t);
        });
    }

    /// <summary>Shows key badges, runs the action (what the shortcut does) and keeps the badges a moment.</summary>
    public async Task Press(string[] keys, Action action, int holdMs = 700)
    {
        Overlay.Keys = keys;
        await Hold(350);
        action();
        await Hold(holdMs);
        Overlay.Keys = [];
    }

    private static double Ease(double t) => t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;

    private void Capture()
    {
        EnsureNothingForeignOnTop();
        var area = Area;
        using var bmp = new Bitmap(area.Width, area.Height);
        using (var g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
            Overlay.Draw(g, area.Size);
        }
        bmp.Save(Path.Combine(_dir, $"{_frame++:D4}.png"), ImageFormat.Png);
    }

    /// <summary>Stops if a window from another program (not ours, not a TestTarget) covers the area.</summary>
    public void EnsureNothingForeignOnTop()
    {
        var allowed = new HashSet<uint> { (uint)Environment.ProcessId };
        foreach (var p in _targets) allowed.Add((uint)p.Id);

        for (IntPtr h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero && h != _stage.Handle; h = GetWindow(h, GW_HWNDNEXT))
        {
            if (!IsWindowVisible(h) || IsCloaked(h)) continue;
            GetWindowRect(h, out var r);
            if (!r.ToRectangle().IntersectsWith(Area)) continue;
            GetWindowThreadProcessId(h, out uint pid);
            if (allowed.Contains(pid)) continue;
            throw new ForeignWindowException(GetClassName(h));
        }
    }

    public void Dispose() => CloseTargets();
}

internal sealed class ForeignWindowException(string windowClass)
    : Exception($"A window from another program is over the recording area (class: {windowClass}).")
{
    public string WindowClass { get; } = windowClass;
}
