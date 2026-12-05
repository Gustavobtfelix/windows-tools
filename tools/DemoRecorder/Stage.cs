using System.Drawing.Drawing2D;

namespace DemoRecorder;

/// <summary>
/// The recording backdrop: a fake code editor covering the recorded area, so nothing from the
/// real desktop ends up in the GIFs, and so transparency has something to show through.
/// </summary>
internal sealed class Stage : Form
{
    private static readonly (string Text, Color Color)[][] Code =
    [
        [("using", Kw), (" System.Drawing;", Fg)],
        [],
        [("// Windows Tools: sempre no topo, transparência e mais", Cm)],
        [("internal sealed class", Kw), (" Overlay", Ty)],
        [("{", Fg)],
        [("    public int", Kw), (" Opacity { ", Fg), ("get", Kw), ("; ", Fg), ("set", Kw), ("; } = ", Fg), ("100", Nu), (";", Fg)],
        [("    public bool", Kw), (" Topmost { ", Fg), ("get", Kw), ("; ", Fg), ("set", Kw), ("; }", Fg)],
        [],
        [("    public void", Kw), (" Apply(", Fg), ("IntPtr", Ty), (" window)", Fg)],
        [("    {", Fg)],
        [("        var", Kw), (" style = Native.GetExStyle(window);", Fg)],
        [("        if", Kw), (" (Opacity < ", Fg), ("100", Nu), (")", Fg)],
        [("            SetLayered(window, Opacity);", Fg)],
        [("        if", Kw), (" (Topmost)", Fg)],
        [("            PinOnTop(window);", Fg)],
        [("    }", Fg)],
        [],
        [("    private static void", Kw), (" SetLayered(", Fg), ("IntPtr", Ty), (" h, ", Fg), ("int", Kw), (" percent)", Fg)],
        [("    {", Fg)],
        [("        // WS_EX_LAYERED + SetLayeredWindowAttributes", Cm)],
        [("    }", Fg)],
        [("}", Fg)],
    ];

    private static Color Kw => Color.FromArgb(86, 156, 214);
    private static Color Ty => Color.FromArgb(78, 201, 176);
    private static Color Fg => Color.FromArgb(212, 212, 212);
    private static Color Cm => Color.FromArgb(106, 153, 85);
    private static Color Nu => Color.FromArgb(181, 206, 168);

    private readonly Font _font = new("Consolas", 15f, GraphicsUnit.Pixel);
    private int _highlight = -1;

    public Stage(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        BackColor = Color.FromArgb(30, 30, 30);
        DoubleBuffered = true;
    }

    protected override bool ShowWithoutActivation => true;

    public int LineHeight => 24;
    public int TextTop => 48;

    /// <summary>Highlights a code line (as if it had been clicked). -1 = none.</summary>
    public void Highlight(int line)
    {
        _highlight = line;
        Invalidate();
        Update();
    }

    /// <summary>Line under a point in stage coordinates, or -1.</summary>
    public int LineAt(Point p)
    {
        int line = (p.Y - TextTop) / LineHeight;
        return line >= 0 && line < Code.Length ? line : -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // Tab bar
        using (var tabBar = new SolidBrush(Color.FromArgb(37, 37, 38)))
            g.FillRectangle(tabBar, 0, 0, Width, 34);
        using (var tab = new SolidBrush(Color.FromArgb(30, 30, 30)))
            g.FillRectangle(tab, 0, 0, 170, 34);
        TextRenderer.DrawText(g, "Overlay.cs", _font, new Point(16, 8), Fg);

        for (int i = 0; i < Code.Length; i++)
        {
            int y = TextTop + i * LineHeight;
            if (i == _highlight)
            {
                using var hl = new SolidBrush(Color.FromArgb(38, 79, 120));
                g.FillRectangle(hl, 0, y - 2, Width, LineHeight);
            }
            TextRenderer.DrawText(g, (i + 1).ToString().PadLeft(3), _font, new Point(8, y), Color.FromArgb(110, 118, 129));
            int x = 60;
            foreach (var (text, color) in Code[i])
            {
                TextRenderer.DrawText(g, text, _font, new Point(x, y), color, TextFormatFlags.NoPadding);
                x += TextRenderer.MeasureText(g, text, _font, Size.Empty, TextFormatFlags.NoPadding).Width;
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _font.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Draws the fake cursor and the pressed-key badges on top of each frame.</summary>
internal sealed class Overlay
{
    public Point? Cursor { get; set; }
    public bool MouseDown { get; set; }
    public bool RightButton { get; set; }
    public string[] Keys { get; set; } = [];

    private static readonly Font KeyFont = new("Segoe UI Semibold", 17f, GraphicsUnit.Pixel);

    public void Draw(Graphics g, Size frame)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Keys.Length > 0) DrawKeys(g, frame);
        if (Cursor is Point c) DrawCursor(g, c);
    }

    private void DrawKeys(Graphics g, Size frame)
    {
        const int pad = 12, gap = 10, height = 38;
        var widths = Keys.Select(k => Math.Max(height, TextRenderer.MeasureText(k, KeyFont).Width + pad * 2)).ToArray();
        int plusW = TextRenderer.MeasureText("+", KeyFont).Width;
        int total = widths.Sum() + (Keys.Length - 1) * (plusW + gap * 2);
        int x = (frame.Width - total) / 2, y = frame.Height - height - 22;

        for (int i = 0; i < Keys.Length; i++)
        {
            var r = new Rectangle(x, y, widths[i], height);
            using (var shadow = RoundRect(new Rectangle(r.X, r.Y + 3, r.Width, r.Height), 8))
            using (var b = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                g.FillPath(b, shadow);
            using (var path = RoundRect(r, 8))
            using (var b = new SolidBrush(Color.FromArgb(245, 245, 245)))
            using (var pen = new Pen(Color.FromArgb(170, 170, 170), 1.5f))
            {
                g.FillPath(b, path);
                g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, Keys[i], KeyFont, r, Color.FromArgb(30, 30, 30),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            x += widths[i];
            if (i < Keys.Length - 1)
            {
                TextRenderer.DrawText(g, "+", KeyFont, new Rectangle(x, y, plusW + gap * 2, height), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += plusW + gap * 2;
            }
        }
    }

    private void DrawCursor(Graphics g, Point c)
    {
        if (MouseDown)
        {
            var ring = RightButton ? Color.FromArgb(200, 255, 170, 60) : Color.FromArgb(200, 76, 194, 255);
            using var b = new SolidBrush(Color.FromArgb(90, ring));
            using var pen = new Pen(ring, 2.5f);
            g.FillEllipse(b, c.X - 18, c.Y - 18, 36, 36);
            g.DrawEllipse(pen, c.X - 18, c.Y - 18, 36, 36);
        }

        // Classic arrow cursor, scaled up a little so it reads well in the GIF.
        PointF[] arrow =
        [
            new(0, 0), new(0, 21), new(5, 16), new(9, 25), new(12, 24), new(8, 15), new(15, 15),
        ];
        var pts = arrow.Select(p => new PointF(c.X + p.X * 1.25f, c.Y + p.Y * 1.25f)).ToArray();
        using var fill = new SolidBrush(Color.White);
        using var outline = new Pen(Color.Black, 1.8f) { LineJoin = LineJoin.Round };
        g.FillPolygon(fill, pts);
        g.DrawPolygon(outline, pts);
    }

    private static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
