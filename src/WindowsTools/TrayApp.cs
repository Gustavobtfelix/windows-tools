using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>App de bandeja: junta atalhos, hook de mouse, aviso na tela e menu.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private const int KeyStep = 10;   // % por toque no teclado
    private const int WheelStep = 5;  // % por "clique" da roda
    private const string PauseHotkey = "Ctrl+Alt+Shift+T";

    private readonly Settings _settings = Settings.Load();
    private readonly WindowManager _wm = new();
    private readonly Osd _osd = new();
    private readonly HotkeyManager _hotkeys = new();
    private readonly MouseHook _mouse;
    private readonly NotifyIcon _tray;

    public TrayApp()
    {
        var failed = new List<string>();
        const uint CA = MOD_CONTROL | MOD_ALT;
        void Reg(uint mods, Keys key, string name, Action action, bool pausable = true)
        {
            if (!_hotkeys.Register(mods, key, name, action, pausable)) failed.Add(name);
        }

        // Este fica sempre ativo, para poder retomar os outros.
        Reg(CA | MOD_SHIFT | MOD_NOREPEAT, Keys.T, PauseHotkey, TogglePaused, pausable: false);
        Reg(CA | MOD_NOREPEAT, Keys.T, "Ctrl+Alt+T", () => ToggleTopmost(WindowManager.ActiveWindow()));
        Reg(CA, Keys.Up, "Ctrl+Alt+↑", () => AdjustOpacity(WindowManager.ActiveWindow(), +KeyStep));
        Reg(CA, Keys.Down, "Ctrl+Alt+↓", () => AdjustOpacity(WindowManager.ActiveWindow(), -KeyStep));
        Reg(CA | MOD_NOREPEAT, Keys.D0, "Ctrl+Alt+0", () => SetOpacity(WindowManager.ActiveWindow(), 100));
        Reg(CA | MOD_NOREPEAT, Keys.NumPad0, "Ctrl+Alt+Num0", () => SetOpacity(WindowManager.ActiveWindow(), 100));
        Reg(CA | MOD_NOREPEAT, Keys.C, "Ctrl+Alt+C", () => ToggleClickThrough(WindowManager.ActiveWindow()));
        Reg(CA | MOD_SHIFT | MOD_NOREPEAT, Keys.C, "Ctrl+Alt+Shift+C", DisableAllClickThrough);

        _mouse = new MouseHook(() => _settings.DragModifier, (h, dir) => AdjustOpacity(h, dir * WheelStep));
        bool hookOk = _mouse.Install();

        // Se o exe mudou de lugar, atualiza o caminho do "iniciar com o Windows".
        if (Settings.AutoStart) Settings.AutoStart = true;

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Create(),
            Text = "Windows Tools",
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip(),
        };
        _tray.ContextMenuStrip.Opening += (_, e) => { BuildMenu(_tray.ContextMenuStrip); e.Cancel = false; };
        _tray.DoubleClick += (_, _) => ShowHelp();

        if (failed.Count > 0 || !hookOk)
        {
            string msg = failed.Count > 0
                ? $"Atalhos em uso por outro programa: {string.Join(", ", failed)}."
                : "";
            if (!hookOk) msg += " Não foi possível ativar os recursos de mouse.";
            _tray.ShowBalloonTip(5000, "Windows Tools", msg.Trim(), ToolTipIcon.Warning);
        }
        else
        {
            _tray.ShowBalloonTip(3000, "Windows Tools está ativo",
                "Ctrl+Alt+T fixa a janela no topo. Clique com o botão direito no ícone para mais opções.",
                ToolTipIcon.Info);
        }
    }

    // ---------- Ações ----------

    /// <summary>Pausa/retoma todos os atalhos (teclado e mouse), exceto o próprio atalho de pausa.</summary>
    private void TogglePaused()
    {
        IntPtr active = WindowManager.ActiveWindow();
        if (_hotkeys.Paused)
        {
            var lost = _hotkeys.Resume();
            _mouse.Enabled = true;
            _osd.ShowMessage("Atalhos ativados", active,
                subtitle: lost.Count > 0 ? $"Em uso por outro programa: {string.Join(", ", lost)}" : $"{PauseHotkey} para pausar");
        }
        else
        {
            _hotkeys.Pause();
            _mouse.Enabled = false;
            _osd.ShowMessage("Atalhos pausados", active, subtitle: $"{PauseHotkey} para reativar");
        }

        var oldIcon = _tray.Icon;
        _tray.Icon = AppIcon.Create(paused: _hotkeys.Paused);
        _tray.Text = _hotkeys.Paused ? "Windows Tools (pausado)" : "Windows Tools";
        oldIcon?.Dispose();
    }

    private void ToggleTopmost(IntPtr h)
    {
        if (!WindowManager.IsManageable(h)) return;
        bool on = !WindowManager.IsTopmost(h);
        if (_wm.SetTopmost(h, on))
            _osd.ShowMessage(on ? "Sempre no topo: ativado" : "Sempre no topo: desativado", h);
        else
            ShowFailure(h);
    }

    private void AdjustOpacity(IntPtr h, int delta)
    {
        if (!WindowManager.IsManageable(h)) return;
        if (_wm.AdjustOpacity(h, delta) is int p) _osd.ShowMessage($"Opacidade: {p}%", h, p);
        else ShowFailure(h);
    }

    private void SetOpacity(IntPtr h, int percent)
    {
        if (!WindowManager.IsManageable(h)) return;
        if (_wm.SetOpacity(h, percent)) _osd.ShowMessage($"Opacidade: {percent}%", h, percent);
        else ShowFailure(h);
    }

    private void ToggleClickThrough(IntPtr h)
    {
        if (!WindowManager.IsManageable(h)) return;
        bool on = !WindowManager.IsClickThrough(h);
        if (!_wm.SetClickThrough(h, on)) ShowFailure(h);
        else if (on) _osd.ShowMessage("Clicar através: ativado", h, subtitle: "Ctrl+Alt+Shift+C desativa em todas as janelas");
        else _osd.ShowMessage("Clicar através: desativado", h);
    }

    private void DisableAllClickThrough()
    {
        int n = _wm.DisableAllClickThrough();
        _osd.ShowMessage("Clicar através: desativado", WindowManager.ActiveWindow(),
            subtitle: n == 1 ? "1 janela voltou a receber cliques" : $"{n} janelas voltaram a receber cliques");
    }

    private void ShowFailure(IntPtr h) =>
        _osd.ShowMessage("Esta janela não permite a alteração", h);

    // ---------- Menu da bandeja ----------

    private void BuildMenu(ContextMenuStrip menu)
    {
        foreach (ToolStripItem old in menu.Items.Cast<ToolStripItem>().ToList()) old.Dispose();
        menu.Items.Clear();

        menu.Items.Add(new ToolStripMenuItem("Windows Tools") { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());

        var windows = new ToolStripMenuItem("Janelas abertas");
        foreach (IntPtr h in WindowManager.ListAppWindows())
            windows.DropDownItems.Add(BuildWindowItem(h));
        if (windows.DropDownItems.Count == 0)
            windows.DropDownItems.Add(new ToolStripMenuItem("(nenhuma)") { Enabled = false });
        menu.Items.Add(windows);

        int modified = _wm.ModifiedCount();
        menu.Items.Add(new ToolStripMenuItem($"Restaurar todas as janelas ({modified})", null,
            (_, _) => _wm.RestoreAll()) { Enabled = modified > 0 });

        menu.Items.Add(new ToolStripSeparator());

        menu.Items.Add(new ToolStripMenuItem("Pausar atalhos", null, (_, _) => TogglePaused())
        {
            Checked = _hotkeys.Paused,
            ShortcutKeyDisplayString = PauseHotkey,
        });

        var drag = new ToolStripMenuItem("Mover/redimensionar com");
        drag.DropDownItems.Add(DragOption("Alt + arrastar", DragModifier.Alt));
        drag.DropDownItems.Add(DragOption("Win + arrastar", DragModifier.Win));
        drag.DropDownItems.Add(DragOption("Desativado", DragModifier.Disabled));
        menu.Items.Add(drag);

        menu.Items.Add(new ToolStripMenuItem("Iniciar com o Windows", null,
            (_, _) => Settings.AutoStart = !Settings.AutoStart) { Checked = Settings.AutoStart });
        menu.Items.Add(new ToolStripMenuItem("Atalhos...", null, (_, _) => ShowHelp()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Sair", null, (_, _) => ExitThread()));
    }

    private ToolStripMenuItem BuildWindowItem(IntPtr h)
    {
        string title = GetWindowText(h);
        if (title.Length > 55) title = title[..54] + "…";
        bool top = WindowManager.IsTopmost(h);
        int opacity = WindowManager.GetOpacity(h);
        bool through = WindowManager.IsClickThrough(h);

        var tags = new List<string>();
        if (opacity < 100) tags.Add($"{opacity}%");
        if (through) tags.Add("clicar através");
        string label = title + (tags.Count > 0 ? $"  ({string.Join(", ", tags)})" : "");
        var item = new ToolStripMenuItem(label) { Checked = top };

        item.DropDownItems.Add(new ToolStripMenuItem("Sempre no topo", null,
            (_, _) => ToggleTopmost(h)) { Checked = top });
        item.DropDownItems.Add(new ToolStripMenuItem("Clicar através", null,
            (_, _) => ToggleClickThrough(h)) { Checked = through });
        item.DropDownItems.Add(new ToolStripSeparator());
        for (int p = 100; p >= 20; p -= 10)
        {
            int value = p;
            item.DropDownItems.Add(new ToolStripMenuItem($"Opacidade {p}%", null,
                (_, _) => SetOpacity(h, value)) { Checked = Math.Abs(opacity - p) < 5 });
        }
        return item;
    }

    private ToolStripMenuItem DragOption(string text, DragModifier value) =>
        new(text, null, (_, _) => { _settings.DragModifier = value; _settings.Save(); })
        {
            Checked = _settings.DragModifier == value,
        };

    private void ShowHelp()
    {
        string drag = _settings.DragModifier switch
        {
            DragModifier.Alt => "Alt",
            DragModifier.Win => "Win",
            _ => null!,
        };
        string dragHelp = _settings.DragModifier == DragModifier.Disabled
            ? "Mover/redimensionar com o mouse: desativado (ative no menu da bandeja)."
            : $"{drag} + arrastar (botão esquerdo)\tmove a janela sob o cursor\n" +
              $"{drag} + arrastar (botão direito)\tredimensiona pela borda/canto mais próximo";

        MessageBox.Show(
            "Ctrl+Alt+T\t\tsempre no topo (liga/desliga)\n" +
            "Ctrl+Alt+↑ / ↓\t\tmais / menos opaca (janela ativa)\n" +
            "Ctrl+Alt+roda do mouse\topacidade da janela sob o cursor\n" +
            "Ctrl+Alt+0\t\topacidade 100%\n" +
            "Ctrl+Alt+C\t\tclicar através da janela ativa (liga/desliga)\n" +
            "Ctrl+Alt+Shift+C\tdesliga clicar através em todas as janelas\n" +
            $"{PauseHotkey}\tpausa/retoma todos os atalhos\n\n" +
            dragHelp + "\n\n" +
            "Pelo menu da bandeja (botão direito no ícone) você também pode\n" +
            "fixar e mudar a opacidade de qualquer janela aberta.\n\n" +
            "Ao sair, todas as janelas voltam ao normal.",
            "Windows Tools — atalhos", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected override void ExitThreadCore()
    {
        _wm.RestoreAll();
        _mouse.Dispose();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _osd.Dispose();
        base.ExitThreadCore();
    }
}
