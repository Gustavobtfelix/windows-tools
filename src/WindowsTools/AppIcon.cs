using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace WindowsTools;

/// <summary>Desenha o ícone da bandeja: uma janela sólida na frente de outra translúcida.</summary>
internal static class AppIcon
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

    /// <param name="paused">Desenha em cinza, para indicar que os atalhos estão pausados.</param>
    public static Icon Create(bool paused = false, int size = 32)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = size / 32f;

            using var back = new SolidBrush(paused ? Color.FromArgb(120, 160, 160, 160) : Color.FromArgb(120, 76, 194, 255));
            using var front = new SolidBrush(paused ? Color.FromArgb(110, 110, 110) : Color.FromArgb(0, 120, 212));
            using var bar = new SolidBrush(Color.White);
            using var outline = new Pen(Color.White, 1.5f * u);

            // Janela de trás (translúcida)
            var r1 = new RectangleF(2 * u, 3 * u, 20 * u, 17 * u);
            FillRounded(g, back, r1, 3 * u);

            // Janela da frente (sempre no topo)
            var r2 = new RectangleF(9 * u, 11 * u, 21 * u, 18 * u);
            FillRounded(g, front, r2, 3 * u);
            DrawRounded(g, outline, r2, 3 * u);
            g.FillRectangle(bar, r2.X + 3 * u, r2.Y + 3 * u, r2.Width - 6 * u, 2.5f * u);
        }
        IntPtr h = bmp.GetHicon();
        using var tmp = Icon.FromHandle(h);
        var icon = (Icon)tmp.Clone();
        DestroyIcon(h);
        return icon;
    }

    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void FillRounded(Graphics g, Brush b, RectangleF r, float radius)
    {
        using var p = Rounded(r, radius);
        g.FillPath(b, p);
    }

    private static void DrawRounded(Graphics g, Pen pen, RectangleF r, float radius)
    {
        using var p = Rounded(r, radius);
        g.DrawPath(pen, p);
    }
}
