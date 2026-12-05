using System;
using System.Runtime.InteropServices;

namespace TestTarget;

internal static class Program
{
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length < 6) return 2;
        string title = args[0];
        string kind = args[1];
        int x = int.Parse(args[2]), y = int.Parse(args[3]);
        int w = int.Parse(args[4]), h = int.Parse(args[5]);

        // Coordenadas em pixels físicos, iguais às do app.
        SetProcessDpiAwarenessContext(new IntPtr(-4));

        if (kind == "wpf")
        {
            var app = new System.Windows.Application();
            var win = new System.Windows.Window
            {
                Title = title,
                WindowStartupLocation = System.Windows.WindowStartupLocation.Manual,
                ShowActivated = false,
                Content = new System.Windows.Controls.TextBlock { Text = title, Margin = new System.Windows.Thickness(20) },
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
        var form = new System.Windows.Forms.Form
        {
            Text = title,
            StartPosition = System.Windows.Forms.FormStartPosition.Manual,
            Bounds = new System.Drawing.Rectangle(x, y, w, h),
        };
        form.Controls.Add(new System.Windows.Forms.Label { Text = title, AutoSize = true, Left = 20, Top = 20 });
        System.Windows.Forms.Application.Run(form);
        return 0;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
