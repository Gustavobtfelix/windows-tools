using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>
/// Atalhos de teclado globais (RegisterHotKey) numa janela só de mensagens.
/// Atalhos "pausáveis" podem ser liberados temporariamente para os outros programas.
/// </summary>
internal sealed class HotkeyManager : NativeWindow, IDisposable
{
    private sealed record Hotkey(uint Modifiers, Keys Key, string Name, Action Action, bool Pausable)
    {
        public bool Registered { get; set; }
    }

    private readonly Dictionary<int, Hotkey> _hotkeys = new();
    private int _nextId = 1;

    public HotkeyManager()
    {
        CreateHandle(new CreateParams { Parent = HWND_MESSAGE });
    }

    public bool Paused { get; private set; }

    /// <summary>Registra um atalho. Retorna false se outro programa já o usa.</summary>
    public bool Register(uint modifiers, Keys key, string name, Action action, bool pausable = true)
    {
        int id = _nextId++;
        var hk = new Hotkey(modifiers, key, name, action, pausable);
        _hotkeys[id] = hk;
        hk.Registered = RegisterHotKey(Handle, id, modifiers, (uint)key);
        return hk.Registered;
    }

    /// <summary>Libera os atalhos pausáveis, para que cheguem aos outros programas.</summary>
    public void Pause()
    {
        foreach (var (id, hk) in _hotkeys)
        {
            if (!hk.Pausable || !hk.Registered) continue;
            UnregisterHotKey(Handle, id);
            hk.Registered = false;
        }
        Paused = true;
    }

    /// <summary>Volta a registrar os atalhos. Retorna os nomes dos que outro programa pegou nesse meio-tempo.</summary>
    public List<string> Resume()
    {
        var failed = new List<string>();
        foreach (var (id, hk) in _hotkeys)
        {
            if (!hk.Pausable || hk.Registered) continue;
            hk.Registered = RegisterHotKey(Handle, id, hk.Modifiers, (uint)hk.Key);
            if (!hk.Registered) failed.Add(hk.Name);
        }
        Paused = false;
        return failed;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && _hotkeys.TryGetValue((int)m.WParam, out var hk))
        {
            hk.Action();
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        foreach (var (id, hk) in _hotkeys)
            if (hk.Registered) UnregisterHotKey(Handle, id);
        _hotkeys.Clear();
        DestroyHandle();
    }
}
