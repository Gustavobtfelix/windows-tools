using System.Runtime.InteropServices;
using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>
/// Hook global de mouse:
///  - modificador + arrastar (botão esquerdo) move a janela sob o cursor;
///  - modificador + arrastar (botão direito) redimensiona pela borda/canto mais próximo;
///  - Ctrl+Alt + roda do mouse muda a opacidade da janela sob o cursor.
/// O callback precisa ser rápido (o Windows remove hooks lentos), então ações com UI são postadas.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    private enum Mode { None, Move, Resize }

    private const int MinWidth = 160;
    private const int MinHeight = 90;
    private const long MoveIntervalMs = 8;

    private readonly LowLevelMouseProc _proc; // mantém referência viva para o GC não coletar
    private readonly SynchronizationContext _ui;
    private readonly Func<DragModifier> _modifier;
    private readonly Action<IntPtr, int> _onWheel;
    private IntPtr _hook;

    private Mode _mode;
    private int _upMessage;
    private IntPtr _target;
    private POINT _startPt;
    private RECT _startRect;
    private int _edgeX, _edgeY; // -1 = esquerda/topo, 0 = nenhum, 1 = direita/baixo
    private long _lastMove;

    public MouseHook(Func<DragModifier> modifier, Action<IntPtr, int> onWheel)
    {
        _proc = Callback;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _modifier = modifier;
        _onWheel = onWheel;
    }

    public bool Install()
    {
        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        return _hook != IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                if (Handle((int)wParam, data)) return 1; // engole o evento
            }
            catch
            {
                _mode = Mode.None; // nunca deixar exceção escapar de um hook
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    /// <summary>Quando false, todos os eventos passam direto (um arraste em andamento termina normalmente).</summary>
    public bool Enabled { get; set; } = true;

    private bool Handle(int msg, MSLLHOOKSTRUCT data)
    {
        if (!Enabled && _mode == Mode.None) return false;
        switch (msg)
        {
            case WM_MOUSEMOVE when _mode != Mode.None:
                long now = Environment.TickCount64;
                if (now - _lastMove >= MoveIntervalMs)
                {
                    _lastMove = now;
                    Apply(data.pt);
                }
                return false; // deixa o cursor andar

            case WM_LBUTTONDOWN or WM_RBUTTONDOWN when _mode == Mode.None && DragModifierDown():
                return BeginDrag(msg, data.pt);

            case WM_LBUTTONUP or WM_RBUTTONUP when _mode != Mode.None && msg == _upMessage:
                Apply(data.pt);
                _mode = Mode.None;
                return true;

            case WM_MOUSEWHEEL when IsKeyDown(VK_CONTROL) && IsKeyDown(VK_MENU) && !IsKeyDown(VK_SHIFT):
            {
                IntPtr target = WindowManager.RootWindowAt(data.pt);
                if (!WindowManager.IsManageable(target)) return false;
                int delta = (short)(data.mouseData >> 16);
                _ui.Post(_ => _onWheel(target, delta > 0 ? 1 : -1), null);
                return true;
            }
        }
        return false;
    }

    private bool DragModifierDown()
    {
        bool alt = IsKeyDown(VK_MENU), ctrl = IsKeyDown(VK_CONTROL), shift = IsKeyDown(VK_SHIFT);
        bool win = IsKeyDown(VK_LWIN) || IsKeyDown(VK_RWIN);
        return _modifier() switch
        {
            // Shift+Alt e Ctrl+Alt continuam livres para os programas (ex.: seleção em coluna).
            DragModifier.Alt => alt && !ctrl && !shift && !win,
            DragModifier.Win => win && !ctrl && !shift && !alt,
            _ => false,
        };
    }

    private bool BeginDrag(int msg, POINT pt)
    {
        IntPtr target = WindowManager.RootWindowAt(pt);
        if (!WindowManager.IsManageable(target) || IsIconic(target)) return false;

        bool resize = msg == WM_RBUTTONDOWN;
        if (IsZoomed(target))
        {
            if (resize) return false;
            UnmaximizeUnderCursor(target, pt);
        }
        if (!GetWindowRect(target, out var rect)) return false;

        _target = target;
        _startPt = pt;
        _startRect = rect;
        _mode = resize ? Mode.Resize : Mode.Move;
        _upMessage = resize ? WM_RBUTTONUP : WM_LBUTTONUP;
        _lastMove = 0;

        if (resize)
        {
            _edgeX = ThirdOf(pt.X - rect.Left, rect.Width);
            _edgeY = ThirdOf(pt.Y - rect.Top, rect.Height);
            if (_edgeX == 0 && _edgeY == 0) _edgeX = _edgeY = 1; // centro: canto inferior direito
        }

        // Uma tecla "vazia" entre o pressionar e o soltar do Alt/Win impede que o
        // programa abra o menu (Alt) ou que o Windows abra o Iniciar (Win).
        keybd_event(VK_MASK, 0, 0, UIntPtr.Zero);
        keybd_event(VK_MASK, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        SetForegroundWindow(target);
        return true;
    }

    private static int ThirdOf(int offset, int size) =>
        offset < size / 3 ? -1 : offset > size * 2 / 3 ? 1 : 0;

    /// <summary>Tira do modo maximizado mantendo o cursor na mesma posição relativa da barra de título.</summary>
    private static void UnmaximizeUnderCursor(IntPtr hWnd, POINT pt)
    {
        GetWindowRect(hWnd, out var max);
        double ratio = max.Width > 0 ? (pt.X - max.Left) / (double)max.Width : 0.5;
        int offsetY = Math.Max(pt.Y - max.Top, 0);
        ShowWindow(hWnd, SW_RESTORE);
        if (!GetWindowRect(hWnd, out var r)) return;
        int x = pt.X - (int)(r.Width * ratio);
        int y = pt.Y - Math.Min(offsetY, r.Height / 2);
        SetWindowPos(hWnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    private void Apply(POINT pt)
    {
        int dx = pt.X - _startPt.X, dy = pt.Y - _startPt.Y;
        var r = _startRect;
        const uint flags = SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_ASYNCWINDOWPOS;

        if (_mode == Mode.Move)
        {
            SetWindowPos(_target, IntPtr.Zero, r.Left + dx, r.Top + dy, 0, 0, flags | SWP_NOSIZE);
            return;
        }

        int l = r.Left, t = r.Top, rt = r.Right, b = r.Bottom;
        if (_edgeX < 0) l = Math.Min(r.Left + dx, rt - MinWidth);
        if (_edgeX > 0) rt = Math.Max(r.Right + dx, l + MinWidth);
        if (_edgeY < 0) t = Math.Min(r.Top + dy, b - MinHeight);
        if (_edgeY > 0) b = Math.Max(r.Bottom + dy, t + MinHeight);
        SetWindowPos(_target, IntPtr.Zero, l, t, rt - l, b - t, flags);
    }
}
