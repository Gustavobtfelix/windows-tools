using System;
using System.Runtime.InteropServices;

namespace TestTarget;

/// <summary>
/// Target window for integration tests and demo recordings, in a separate process.
/// Usage: TestTarget.exe &lt;title&gt; winforms|wpf &lt;x&gt; &lt;y&gt; &lt;width&gt; &lt;height&gt; [body] [light|dark]
/// "body" uses '|' as a line break. Windows never take focus when they open.
/// </summary>
internal static class Program
{
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length < 6) return 2;
        string title = args[0];
        string kind = args[1];
        int x = int.Parse(args[2]), y = int.Parse(args[3]);
        int w = int.Parse(args[4]), h = int.Parse(args[5]);
        string body = args.Length > 6 ? args[6].Replace('|', '\n') : title;
        bool dark = args.Length > 7 && args[7] == "dark";

        // Physical pixels, same as the app.
        SetProcessDpiAwarenessContext(new IntPtr(-4));

        var back = dark ? System.Drawing.Color.FromArgb(32, 32, 32) : System.Drawing.Color.White;
        var fore = dark ? System.Drawing.Color.FromArgb(230, 230, 230) : System.Drawing.Color.FromArgb(30, 30, 30);

        if (kind == "wpf")
        {
            var app = new System.Windows.Application();
            var win = new System.Windows.Window
            {
                Title = title,
                WindowStartupLocation = System.Windows.WindowStartupLocation.Manual,
                ShowActivated = false,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(back.R, back.G, back.B)),
                Content = new System.Windows.Controls.TextBlock
                {
                    Text = body,
                    Margin = new System.Windows.Thickness(18),
                    FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                    FontSize = 16,
                    Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(fore.R, fore.G, fore.B)),
                },
            };
            win.SourceInitialized += (_, _) =>
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(win).Handle;
                SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, 0x4 | 0x10);
            };
            app.Run(win);
            return 0;
        }

        System.Windows.Forms.Application.EnableVisualStyles();
        var form = new NoActivateForm
        {
            Text = title,
            StartPosition = System.Windows.Forms.FormStartPosition.Manual,
            Bounds = new System.Drawing.Rectangle(x, y, w, h),
            BackColor = back,
        };
        form.Controls.Add(new System.Windows.Forms.Label
        {
            Text = body,
            Dock = System.Windows.Forms.DockStyle.Fill,
            Padding = new System.Windows.Forms.Padding(14),
            Font = new System.Drawing.Font("Segoe UI", 12f),
            ForeColor = fore,
        });
        System.Windows.Forms.Application.Run(form);
        return 0;
    }

    private sealed class NoActivateForm : System.Windows.Forms.Form
    {
        protected override bool ShowWithoutActivation => true;
    }
}
