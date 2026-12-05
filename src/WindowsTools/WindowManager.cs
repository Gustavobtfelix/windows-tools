using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>
/// Aplica "sempre no topo" e opacidade em janelas de outros programas e guarda
/// o estado original de cada uma, para poder desfazer tudo ao sair.
/// </summary>
internal sealed class WindowManager
{
    public const int MinOpacity = 10;

    private sealed class State
    {
        public bool TopmostByUs;
        public bool ClickThroughByUs;
        public bool OpacityChanged;
        /// <summary>A janela está pronta para opacidade/clicar através (layered + atributos salvos).</summary>
        public bool LayerPrepared;
        public bool LayeredByUs;
        public uint OrigKey;
        public byte OrigAlpha = 255;
        public uint OrigFlags;
    }

    private static readonly HashSet<string> ShellClasses = new(StringComparer.Ordinal)
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
        "MultitaskingViewFrame", "XamlExplorerHostIslandWindow", "ForegroundStaging",
        "Windows.UI.Core.CoreWindow", "NotifyIconOverflowWindow",
        "TopLevelWindowForOverflowXamlIsland", "Shell_InputSwitchTopLevelWindow",
        "TaskListThumbnailWnd", "#32768",
    };

    private static readonly uint OwnPid = (uint)Environment.ProcessId;
    private readonly Dictionary<IntPtr, State> _states = new();

    /// <summary>Janela que pode ser manipulada (não é desktop, barra de tarefas nem o próprio app).</summary>
    public static bool IsManageable(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero || !IsWindow(hWnd) || !IsWindowVisible(hWnd)) return false;
        GetWindowThreadProcessId(hWnd, out uint pid);
        if (pid == OwnPid) return false;
        return !ShellClasses.Contains(GetClassName(hWnd));
    }

    /// <summary>Janela de topo sob um ponto da tela.</summary>
    public static IntPtr RootWindowAt(POINT pt)
    {
        IntPtr h = WindowFromPoint(pt);
        return h == IntPtr.Zero ? IntPtr.Zero : GetAncestor(h, GA_ROOT);
    }

    /// <summary>Janela ativa (em foco).</summary>
    public static IntPtr ActiveWindow()
    {
        IntPtr h = GetForegroundWindow();
        return h == IntPtr.Zero ? IntPtr.Zero : GetAncestor(h, GA_ROOT);
    }

    /// <summary>Janelas que aparecem no Alt+Tab, para listar no menu da bandeja.</summary>
    public static List<IntPtr> ListAppWindows()
    {
        var list = new List<IntPtr>();
        EnumWindows((h, _) =>
        {
            if (!IsManageable(h) || IsCloaked(h)) return true;
            if (GetWindow(h, GW_OWNER) != IntPtr.Zero) return true;
            int ex = GetExStyle(h);
            if ((ex & WS_EX_TOOLWINDOW) != 0 && (ex & WS_EX_APPWINDOW) == 0) return true;
            if (string.IsNullOrWhiteSpace(GetWindowText(h))) return true;
            list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static bool IsTopmost(IntPtr hWnd) => (GetExStyle(hWnd) & WS_EX_TOPMOST) != 0;

    public bool SetTopmost(IntPtr hWnd, bool on)
    {
        SetWindowPos(hWnd, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
        // Janelas de administrador ignoram a chamada sem erro claro: confere o resultado.
        if (IsTopmost(hWnd) != on) return false;
        if (on) GetState(hWnd).TopmostByUs = true;
        else if (_states.TryGetValue(hWnd, out var s)) s.TopmostByUs = false;
        return true;
    }

    /// <summary>Opacidade atual em porcentagem (10–100).</summary>
    public static int GetOpacity(IntPtr hWnd)
    {
        if ((GetExStyle(hWnd) & WS_EX_LAYERED) == 0) return 100;
        if (!GetLayeredWindowAttributes(hWnd, out _, out byte alpha, out uint flags)) return 100;
        if ((flags & LWA_ALPHA) == 0) return 100;
        return (int)Math.Round(alpha * 100 / 255.0);
    }

    /// <summary>Define a opacidade em porcentagem. Retorna false se a janela não aceitar.</summary>
    public bool SetOpacity(IntPtr hWnd, int percent)
    {
        percent = Math.Clamp(percent, MinOpacity, 100);
        byte alpha = (byte)Math.Round(percent * 255 / 100.0);
        var st = GetState(hWnd);
        if (!st.LayerPrepared && percent == 100) return true;
        if (!PrepareLayer(hWnd, st)) return false;

        uint flags = st.LayeredByUs ? LWA_ALPHA : st.OrigFlags | LWA_ALPHA;
        if (!SetLayeredWindowAttributes(hWnd, st.OrigKey, alpha, flags)) return false;
        st.OpacityChanged = percent < 100;
        ReleaseLayerIfUnused(hWnd, st);
        return true;
    }

    /// <summary>A janela deixa os cliques passarem para o que está atrás dela.</summary>
    public static bool IsClickThrough(IntPtr hWnd) =>
        (GetExStyle(hWnd) & (WS_EX_LAYERED | WS_EX_TRANSPARENT)) == (WS_EX_LAYERED | WS_EX_TRANSPARENT);

    /// <summary>Liga/desliga "clicar através". Retorna false se a janela não aceitar.</summary>
    public bool SetClickThrough(IntPtr hWnd, bool on)
    {
        var st = GetState(hWnd);
        if (on)
        {
            // WS_EX_TRANSPARENT só deixa o mouse passar em janelas "layered".
            if (!PrepareLayer(hWnd, st)) return false;
            SetExStyle(hWnd, GetExStyle(hWnd) | WS_EX_TRANSPARENT);
            if (!IsClickThrough(hWnd))
            {
                ReleaseLayerIfUnused(hWnd, st);
                return false;
            }
            st.ClickThroughByUs = true;
            return true;
        }

        SetExStyle(hWnd, GetExStyle(hWnd) & ~WS_EX_TRANSPARENT);
        if (IsClickThrough(hWnd)) return false;
        st.ClickThroughByUs = false;
        ReleaseLayerIfUnused(hWnd, st);
        return true;
    }

    /// <summary>Deixa a janela "layered", guardando os atributos originais se ela já era.</summary>
    private static bool PrepareLayer(IntPtr hWnd, State st)
    {
        if (st.LayerPrepared) return true;
        int ex = GetExStyle(hWnd);
        if ((ex & WS_EX_LAYERED) != 0)
        {
            // Já era "layered" antes de nós. Se a janela desenha com alfa por pixel
            // (UpdateLayeredWindow) não dá para mexer sem quebrá-la.
            if (!GetLayeredWindowAttributes(hWnd, out st.OrigKey, out st.OrigAlpha, out st.OrigFlags))
                return false;
        }
        else
        {
            SetExStyle(hWnd, ex | WS_EX_LAYERED);
            if ((GetExStyle(hWnd) & WS_EX_LAYERED) == 0) return false;
            // Uma janela layered sem atributos fica invisível: começa 100% opaca.
            SetLayeredWindowAttributes(hWnd, 0, 255, LWA_ALPHA);
            st.LayeredByUs = true;
        }
        st.LayerPrepared = true;
        return true;
    }

    /// <summary>Desfaz o "layered" quando nem opacidade nem clicar através precisam mais dele.</summary>
    private static void ReleaseLayerIfUnused(IntPtr hWnd, State st)
    {
        if (!st.LayerPrepared || st.OpacityChanged || st.ClickThroughByUs) return;
        if (st.LayeredByUs)
        {
            SetLayeredWindowAttributes(hWnd, 0, 255, LWA_ALPHA);
            SetExStyle(hWnd, GetExStyle(hWnd) & ~WS_EX_LAYERED);
            st.LayeredByUs = false;
        }
        else
        {
            SetLayeredWindowAttributes(hWnd, st.OrigKey, st.OrigAlpha, st.OrigFlags);
        }
        st.LayerPrepared = false;
    }

    /// <summary>Soma <paramref name="delta"/> pontos percentuais à opacidade. Retorna o novo valor ou null.</summary>
    public int? AdjustOpacity(IntPtr hWnd, int delta)
    {
        int current = GetOpacity(hWnd);
        int step = Math.Abs(delta);
        // Arredonda para múltiplos do passo, para não ficar em valores "quebrados".
        int target = (int)(Math.Round((current + delta) / (double)step) * step);
        target = Math.Clamp(target, MinOpacity, 100);
        return SetOpacity(hWnd, target) ? target : null;
    }

    /// <summary>Desfaz topo e transparência de uma janela.</summary>
    public void Restore(IntPtr hWnd)
    {
        if (!_states.TryGetValue(hWnd, out var st)) return;
        if (IsWindow(hWnd))
        {
            if (st.TopmostByUs && IsTopmost(hWnd))
                SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            if (st.ClickThroughByUs)
                SetExStyle(hWnd, GetExStyle(hWnd) & ~WS_EX_TRANSPARENT);
            st.ClickThroughByUs = false;
            st.OpacityChanged = false;
            ReleaseLayerIfUnused(hWnd, st);
        }
        _states.Remove(hWnd);
    }

    /// <summary>Desfaz tudo o que o app alterou, em todas as janelas.</summary>
    public void RestoreAll()
    {
        foreach (var h in _states.Keys.ToList()) Restore(h);
    }

    /// <summary>Quantidade de janelas alteradas que ainda existem.</summary>
    public int ModifiedCount()
    {
        Prune();
        return _states.Values.Count(s => s.TopmostByUs || s.OpacityChanged || s.ClickThroughByUs);
    }

    /// <summary>Desliga "clicar através" em todas as janelas. Retorna quantas foram alteradas.</summary>
    public int DisableAllClickThrough()
    {
        Prune();
        var targets = _states.Where(kv => kv.Value.ClickThroughByUs).Select(kv => kv.Key).ToList();
        foreach (var h in targets) SetClickThrough(h, false);
        return targets.Count;
    }

    private State GetState(IntPtr hWnd)
    {
        Prune();
        if (!_states.TryGetValue(hWnd, out var st))
        {
            st = new State();
            _states[hWnd] = st;
        }
        return st;
    }

    private void Prune()
    {
        foreach (var h in _states.Keys.Where(h => !IsWindow(h)).ToList())
            _states.Remove(h);
    }
}
