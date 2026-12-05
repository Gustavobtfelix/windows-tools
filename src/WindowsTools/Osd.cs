using System.Drawing.Drawing2D;
using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>
/// Aviso rápido na tela ("Sempre no topo: ativado", "Opacidade 70%"), que não
/// rouba o foco e deixa os cliques passarem.
/// </summary>
internal sealed class Osd : Form
{
    private const int Pad = 18;
    private readonly System.Windows.Forms.Timer _hideTimer = new() { Interval = 1300 };
    private readonly Font _titleFont = new("Segoe UI Semibold", 13f);
    private readonly Font _subFont = new("Segoe UI", 9f);
    private string _title = "";
    private string _subtitle = "";
    private int? _percent;

    public Osd()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.FromArgb(32, 32, 32);
        ForeColor = Color.White;
        DoubleBuffered = true;
        Opacity = 0.92;
        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); Hide(); };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOPMOST;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int pref = DWMWCP_ROUND; // cantos arredondados no Windows 11
        DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
    }

    /// <summary>Mostra a mensagem centralizada sobre a janela alvo.</summary>
    /// <param name="subtitle">Texto menor abaixo do título; se omitido, usa o título da janela.</param>
    public void ShowMessage(string title, IntPtr target, int? percent = null, string? subtitle = null)
    {
        _title = title;
        _subtitle = Truncate(subtitle ?? GetWindowText(target), 60);
        _percent = percent;

        Rectangle area = GetWindowRect(target, out var r) && r.Width > 0
            ? r.ToRectangle()
            : Screen.FromPoint(Cursor.Position).WorkingArea;
        // Se a janela estiver fora da tela, usa o monitor onde ela está.
        area = Rectangle.Intersect(area, Screen.FromRectangle(area).WorkingArea);
        if (area.IsEmpty) area = Screen.FromPoint(Cursor.Position).WorkingArea;

        var t = TextRenderer.MeasureText(_title, _titleFont);
        var s = _subtitle.Length > 0 ? TextRenderer.MeasureText(_subtitle, _subFont) : Size.Empty;
        int w = Math.Max(Math.Max(t.Width, s.Width), 240) + Pad * 2;
        int h = Pad + t.Height + (s.Height > 0 ? s.Height + 2 : 0) + (percent.HasValue ? 16 : 0) + Pad;
        Bounds = new Rectangle(area.Left + (area.Width - w) / 2, area.Top + (area.Height - h) / 2, w, h);

        if (!Visible) Show();
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        Invalidate();
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        int y = Pad;
        var t = TextRenderer.MeasureText(_title, _titleFont);
        TextRenderer.DrawText(g, _title, _titleFont, new Rectangle(0, y, Width, t.Height), ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        y += t.Height;

        if (_subtitle.Length > 0)
        {
            var s = TextRenderer.MeasureText(_subtitle, _subFont);
            TextRenderer.DrawText(g, _subtitle, _subFont, new Rectangle(0, y + 2, Width, s.Height),
                Color.FromArgb(170, 170, 170), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            y += s.Height + 2;
        }

        if (_percent is int p)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bar = new Rectangle(Pad, y + 8, Width - Pad * 2, 6);
            using var bg = new SolidBrush(Color.FromArgb(70, 70, 70));
            using var fg = new SolidBrush(Color.FromArgb(76, 194, 255));
            g.FillRectangle(bg, bar);
            g.FillRectangle(fg, bar with { Width = bar.Width * p / 100 });
        }
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hideTimer.Dispose();
            _titleFont.Dispose();
            _subFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
