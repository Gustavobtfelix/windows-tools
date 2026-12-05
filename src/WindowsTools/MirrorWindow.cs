using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>
/// "Modo espelho": para apps que recusam transparência (ex.: apps WPF como o Streamer.bot),
/// mostra uma cópia ao vivo da janela (miniatura do DWM, a mesma da barra de tarefas) numa
/// janela nossa, onde opacidade, topo e clicar através funcionam. A original vai para fora
/// da tela enquanto o espelho existir e volta ao lugar dele quando o espelho é desligado.
/// </summary>
internal sealed class MirrorWindow : Form
{
    public IntPtr Source { get; }
    public int OpacityPercent { get; private set; } = 100;
    public bool ClickThrough { get; private set; }

    /// <summary>A original foi fechada ou voltou para a tela por conta própria.</summary>
    public event Action<MirrorWindow>? SourceLost;

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 250 };
    private IntPtr _thumb;
    private bool _topmost;
    private bool _syncing;
    // Distância entre o retângulo da janela e a parte visível (bordas invisíveis).
    private int _insL, _insT, _insR, _insB;

    private MirrorWindow(IntPtr source)
    {
        Source = source;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        Text = GetWindowText(source);
        _timer.Tick += (_, _) => Tick();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_LAYERED;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowManager.AllowOwnWindow(Handle);
        SetLayeredWindowAttributes(Handle, 0, 255, LWA_ALPHA);
        // Fundo "de vidro": só a miniatura aparece, o resto é transparente.
        var m = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(Handle, ref m);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        WindowManager.DisallowOwnWindow(Handle);
        base.OnHandleDestroyed(e);
    }

    /// <summary>Cria o espelho sobre a janela e tira a original da tela. Retorna null se não for possível.</summary>
    public static MirrorWindow? Create(IntPtr source, int opacity, bool clickThrough)
    {
        if (!IsWindow(source) || IsIconic(source)) return null;
        if (IsZoomed(source)) ShowWindow(source, SW_RESTORE);
        if (!GetWindowRect(source, out var wr)) return null;
        var vis = GetVisibleBounds(source);

        var mirror = new MirrorWindow(source)
        {
            _insL = vis.Left - wr.Left,
            _insT = vis.Top - wr.Top,
            _insR = wr.Right - vis.Right,
            _insB = wr.Bottom - vis.Bottom,
            Bounds = vis.ToRectangle(),
        };
        mirror.Show();
        mirror.Bounds = vis.ToRectangle(); // de novo, já com o DPI do monitor certo

        if (DwmRegisterThumbnail(mirror.Handle, source, out IntPtr thumb) != 0)
        {
            mirror.Dispose();
            return null;
        }
        mirror._thumb = thumb;
        mirror.SetOpacity(opacity);
        mirror.SetClickThrough(clickThrough);
        mirror.SetTopmost(WindowManager.IsTopmost(source));

        // Põe o espelho exatamente onde a original está na pilha de janelas, e tira a original da tela.
        SetWindowPos(mirror.Handle, source, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        var vs = SystemInformation.VirtualScreen;
        SetWindowPos(source, IntPtr.Zero, vs.Right + 100, wr.Top, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        if (!GetWindowRect(source, out var moved) || moved.Left == wr.Left)
        {
            // Não deu para mover (ex.: janela de administrador): espelho não faria sentido.
            mirror.Release(restoreSource: false);
            return null;
        }

        mirror._timer.Start();
        return mirror;
    }

    public void SetOpacity(int percent)
    {
        OpacityPercent = Math.Clamp(percent, WindowManager.MinOpacity, 100);
        UpdateThumbnail();
    }

    public void SetClickThrough(bool on)
    {
        int ex = GetExStyle(Handle);
        SetExStyle(Handle, on ? ex | WS_EX_TRANSPARENT : ex & ~WS_EX_TRANSPARENT);
        ClickThrough = on;
    }

    public void SetTopmost(bool on)
    {
        SetWindowPos(Handle, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        _topmost = on;
    }

    /// <summary>Desliga o espelho; com <paramref name="restoreSource"/>, devolve a original ao lugar do espelho.</summary>
    public void Release(bool restoreSource)
    {
        _timer.Stop();
        if (restoreSource && IsWindow(Source))
        {
            var b = Bounds;
            // Coloca a original logo abaixo do espelho: ela assume o mesmo lugar na pilha.
            SetWindowPos(Source, Handle,
                b.Left - _insL, b.Top - _insT,
                b.Width + _insL + _insR, b.Height + _insT + _insB,
                SWP_NOACTIVATE);
        }
        if (_thumb != IntPtr.Zero)
        {
            DwmUnregisterThumbnail(_thumb);
            _thumb = IntPtr.Zero;
        }
        Close();
        Dispose();
    }

    private void UpdateThumbnail()
    {
        if (_thumb == IntPtr.Zero || !GetWindowRect(Source, out var wr)) return;
        var props = new DWM_THUMBNAIL_PROPERTIES
        {
            dwFlags = DWM_TNP_RECTDESTINATION | DWM_TNP_RECTSOURCE | DWM_TNP_OPACITY | DWM_TNP_VISIBLE | DWM_TNP_SOURCECLIENTAREAONLY,
            rcDestination = new RECT { Left = 0, Top = 0, Right = ClientSize.Width, Bottom = ClientSize.Height },
            rcSource = new RECT { Left = _insL, Top = _insT, Right = wr.Width - _insR, Bottom = wr.Height - _insB },
            opacity = (byte)Math.Round(OpacityPercent * 255 / 100.0),
            fVisible = true,
            fSourceClientAreaOnly = false,
        };
        DwmUpdateThumbnailProperties(_thumb, ref props);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        // Redimensionado pelo usuário (Alt + botão direito): redimensiona a original junto.
        if (!_syncing && _thumb != IntPtr.Zero && IsWindow(Source))
        {
            SetWindowPos(Source, IntPtr.Zero, 0, 0,
                Width + _insL + _insR, Height + _insT + _insB,
                SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS);
        }
        UpdateThumbnail();
    }

    private void Tick()
    {
        if (!IsWindow(Source))
        {
            SourceLost?.Invoke(this);
            return;
        }

        GetWindowRect(Source, out var wr);
        // A original voltou para a tela (pelo usuário ou pelo Windows): encerra o espelho.
        if (!IsIconic(Source) && SystemInformation.VirtualScreen.IntersectsWith(wr.ToRectangle()))
        {
            SourceLost?.Invoke(this);
            return;
        }

        // O app mudou o tamanho da própria janela: acompanha.
        var size = new Size(wr.Width - _insL - _insR, wr.Height - _insT - _insB);
        if (!IsIconic(Source) && size.Width > 0 && size.Height > 0 && size != Size
            && (Control.MouseButtons & MouseButtons.Right) == 0)
        {
            _syncing = true;
            Size = size;
            _syncing = false;
        }

        string title = GetWindowText(Source);
        if (title != Text) Text = title;
        if (_topmost != WindowManager.IsTopmost(Source)) SetTopmost(WindowManager.IsTopmost(Source));
        UpdateThumbnail();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
