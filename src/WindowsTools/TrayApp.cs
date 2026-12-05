using WindowsTools.Localization;
using static WindowsTools.Native;

namespace WindowsTools;

/// <summary>Tray app: wires up shortcuts, the mouse hook, on-screen messages and the menu.</summary>
internal sealed class TrayApp : ApplicationContext
{
    public const string AppName = "Windows Tools";

    private const int KeyStep = 10;   // % per key press
    private const int WheelStep = 5;  // % per wheel notch
    private const string PauseHotkey = "Ctrl+Alt+Shift+T";

    private readonly Settings _settings = Settings.Load();
    private readonly WindowManager _wm = new();
    private readonly MirrorManager _mirrors = new();
    private readonly Osd _osd = new();
    private readonly HotkeyManager _hotkeys = new();
    private readonly MouseHook _mouse;
    private readonly NotifyIcon _tray;

    /// <remarks>The language must already be set (<see cref="Lang.Use"/>, done in Program).</remarks>
    public TrayApp()
    {
        var failed = new List<string>();
        const uint CA = MOD_CONTROL | MOD_ALT;
        void Reg(uint mods, Keys key, string name, Action action, bool pausable = true)
        {
            if (!_hotkeys.Register(mods, key, name, action, pausable)) failed.Add(name);
        }

        // Never paused, so the other shortcuts can always be resumed.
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

        // If the exe was moved, refresh the "start with Windows" path.
        if (Settings.AutoStart) Settings.AutoStart = true;

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Create(),
            Text = AppName,
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip(),
        };
        _tray.ContextMenuStrip.Opening += (_, e) => { BuildMenu(_tray.ContextMenuStrip); e.Cancel = false; };
        _tray.DoubleClick += (_, _) => ShowHelp();

        var t = Lang.T;
        if (failed.Count > 0 || !hookOk)
        {
            string msg = failed.Count > 0 ? t.HotkeysTakenAtStartup(string.Join(", ", failed)) : "";
            if (!hookOk) msg += " " + t.MouseFeaturesFailed;
            _tray.ShowBalloonTip(5000, AppName, msg.Trim(), ToolTipIcon.Warning);
        }
        else
        {
            _tray.ShowBalloonTip(3000, t.StartupTitle, t.StartupBody, ToolTipIcon.Info);
        }
    }

    // ---------- Actions ----------

    /// <summary>Pauses/resumes every shortcut (keyboard and mouse) except the pause shortcut itself.</summary>
    private void TogglePaused()
    {
        var t = Lang.T;
        IntPtr active = WindowManager.ActiveWindow();
        if (_hotkeys.Paused)
        {
            var lost = _hotkeys.Resume();
            _mouse.Enabled = true;
            _osd.ShowMessage(t.HotkeysEnabled, active,
                subtitle: lost.Count > 0 ? t.HotkeysTaken(string.Join(", ", lost)) : t.PressToPause(PauseHotkey));
        }
        else
        {
            _hotkeys.Pause();
            _mouse.Enabled = false;
            _osd.ShowMessage(t.HotkeysPaused, active, subtitle: t.PressToResume(PauseHotkey));
        }

        var oldIcon = _tray.Icon;
        _tray.Icon = AppIcon.Create(paused: _hotkeys.Paused);
        UpdateTrayText();
        oldIcon?.Dispose();
    }

    private void UpdateTrayText() =>
        _tray.Text = _hotkeys.Paused ? Lang.T.TrayTooltipPaused : AppName;

    // Every action works on the original window: if the target is a mirror, Resolve returns the original.
    // When an app refuses transparency/click-through, mirror mode is turned on automatically.

    private int CurrentOpacity(IntPtr h) => _mirrors.Get(h)?.OpacityPercent ?? WindowManager.GetOpacity(h);
    private bool CurrentClickThrough(IntPtr h) => _mirrors.Get(h)?.ClickThrough ?? WindowManager.IsClickThrough(h);

    /// <summary>Where to show the on-screen message: on the mirror, if any (the original is off-screen).</summary>
    private IntPtr Visible(IntPtr h) => _mirrors.Get(h) is { IsLive: false } m ? m.Handle : h;

    private void ToggleTopmost(IntPtr h)
    {
        h = _mirrors.Resolve(h);
        if (!WindowManager.IsManageable(h)) return;
        bool on = !WindowManager.IsTopmost(h);
        if (!_wm.SetTopmost(h, on))
        {
            ShowFailure(h);
            return;
        }
        _mirrors.Get(h)?.SetTopmost(on);
        _osd.ShowMessage(on ? Lang.T.TopmostOn : Lang.T.TopmostOff, Visible(h));
    }

    private void AdjustOpacity(IntPtr h, int delta)
    {
        h = _mirrors.Resolve(h);
        if (!WindowManager.IsManageable(h)) return;
        SetOpacity(h, OpacityMath.Step(CurrentOpacity(h), delta));
    }

    private void SetOpacity(IntPtr h, int percent)
    {
        var t = Lang.T;
        h = _mirrors.Resolve(h);
        if (!WindowManager.IsManageable(h)) return;
        percent = OpacityMath.Clamp(percent);

        if (_mirrors.Get(h) is { } mirror)
        {
            mirror.ShowMirror(); // if the real window was on screen, bring the mirror back to show the effect
            mirror.SetOpacity(percent);
            if (percent == 100 && !mirror.ClickThrough)
            {
                _mirrors.Remove(h);
                _osd.ShowMessage(t.Opacity(100), h, 100, t.MirrorOff);
            }
            else _osd.ShowMessage(t.Opacity(percent), mirror.Handle, percent, t.MirrorHint);
            return;
        }

        if (_wm.SetOpacity(h, percent))
        {
            _osd.ShowMessage(t.Opacity(percent), h, percent);
            return;
        }

        // The app refused: force it with mirror mode.
        if (_mirrors.Create(h, percent, clickThrough: false) is { } created)
            _osd.ShowMessage(t.Opacity(percent), created.Handle, percent, t.MirrorHint);
        else
            ShowFailure(h);
    }

    private void ToggleClickThrough(IntPtr h)
    {
        h = _mirrors.Resolve(h);
        if (!WindowManager.IsManageable(h)) return;

        if (_mirrors.Get(h) is { } mirror)
        {
            mirror.ShowMirror();
            bool turnOn = !mirror.ClickThrough;
            mirror.SetClickThrough(turnOn);
            if (!turnOn && mirror.OpacityPercent == 100)
            {
                _mirrors.Remove(h);
                _osd.ShowMessage(Lang.T.ClickThroughOff, h, subtitle: Lang.T.MirrorOff);
            }
            else ShowClickThroughMessage(mirror.Handle, turnOn, mirrored: true);
            return;
        }

        bool on = !WindowManager.IsClickThrough(h);
        if (_wm.SetClickThrough(h, on))
        {
            ShowClickThroughMessage(h, on, mirrored: false);
            return;
        }

        // The app refused: force it with mirror mode.
        if (on && _mirrors.Create(h, 100, clickThrough: true) is { } created)
            ShowClickThroughMessage(created.Handle, true, mirrored: true);
        else
            ShowFailure(h);
    }

    private void ShowClickThroughMessage(IntPtr target, bool on, bool mirrored)
    {
        var t = Lang.T;
        string? sub = on ? t.ClickThroughDisableAllHint : null;
        if (mirrored) sub = on ? t.MirrorClickThroughHint : t.MirrorHint;
        _osd.ShowMessage(on ? t.ClickThroughOn : t.ClickThroughOff, target, subtitle: sub);
    }

    private void DisableAllClickThrough()
    {
        int n = _wm.DisableAllClickThrough();
        foreach (var mirror in _mirrors.All.Where(m => m.ClickThrough))
        {
            mirror.SetClickThrough(false);
            if (mirror.OpacityPercent == 100) _mirrors.Remove(mirror.Source);
            n++;
        }
        _osd.ShowMessage(Lang.T.ClickThroughOff, WindowManager.ActiveWindow(),
            subtitle: Lang.T.WindowsReceiveClicksAgain(n));
    }

    private void RestoreAll()
    {
        _mirrors.RemoveAll();
        _wm.RestoreAll();
    }

    private void ShowFailure(IntPtr h) => _osd.ShowMessage(Lang.T.ChangeNotAllowed, h);

    // ---------- Tray menu ----------

    private void BuildMenu(ContextMenuStrip menu)
    {
        var t = Lang.T;
        foreach (ToolStripItem old in menu.Items.Cast<ToolStripItem>().ToList()) old.Dispose();
        menu.Items.Clear();

        menu.Items.Add(new ToolStripMenuItem(AppName) { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());

        var windows = new ToolStripMenuItem(t.MenuOpenWindows);
        foreach (IntPtr h in WindowManager.ListAppWindows())
            windows.DropDownItems.Add(BuildWindowItem(h));
        if (windows.DropDownItems.Count == 0)
            windows.DropDownItems.Add(new ToolStripMenuItem(t.MenuNoWindows) { Enabled = false });
        menu.Items.Add(windows);

        int modified = _wm.ModifiedCount() + _mirrors.Count;
        menu.Items.Add(new ToolStripMenuItem(t.MenuRestoreAll(modified), null,
            (_, _) => RestoreAll()) { Enabled = modified > 0 });

        menu.Items.Add(new ToolStripSeparator());

        menu.Items.Add(new ToolStripMenuItem(t.MenuPauseShortcuts, null, (_, _) => TogglePaused())
        {
            Checked = _hotkeys.Paused,
            ShortcutKeyDisplayString = PauseHotkey,
        });

        var drag = new ToolStripMenuItem(t.MenuDragWith);
        drag.DropDownItems.Add(DragOption(t.MenuDragAlt, DragModifier.Alt));
        drag.DropDownItems.Add(DragOption(t.MenuDragWin, DragModifier.Win));
        drag.DropDownItems.Add(DragOption(t.MenuDragDisabled, DragModifier.Disabled));
        menu.Items.Add(drag);

        menu.Items.Add(BuildLanguageMenu());
        menu.Items.Add(new ToolStripMenuItem(t.MenuStartWithWindows, null,
            (_, _) => Settings.AutoStart = !Settings.AutoStart) { Checked = Settings.AutoStart });
        menu.Items.Add(new ToolStripMenuItem(t.MenuShortcuts, null, (_, _) => ShowHelp()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(t.MenuExit, null, (_, _) => ExitThread()));
    }

    private ToolStripMenuItem BuildWindowItem(IntPtr h)
    {
        var t = Lang.T;
        string title = GetWindowText(h);
        if (title.Length > 55) title = title[..54] + "…";
        bool top = WindowManager.IsTopmost(h);
        int opacity = CurrentOpacity(h);
        bool through = CurrentClickThrough(h);

        var tags = new List<string>();
        if (opacity < 100) tags.Add($"{opacity}%");
        if (through) tags.Add(t.TagClickThrough);
        if (_mirrors.Get(h) != null) tags.Add(t.TagMirror);
        string label = title + (tags.Count > 0 ? $"  ({string.Join(", ", tags)})" : "");
        var item = new ToolStripMenuItem(label) { Checked = top };

        item.DropDownItems.Add(new ToolStripMenuItem(t.MenuTopmost, null,
            (_, _) => ToggleTopmost(h)) { Checked = top });
        item.DropDownItems.Add(new ToolStripMenuItem(t.MenuClickThrough, null,
            (_, _) => ToggleClickThrough(h)) { Checked = through });
        item.DropDownItems.Add(new ToolStripSeparator());
        for (int p = 100; p >= 20; p -= 10)
        {
            int value = p;
            item.DropDownItems.Add(new ToolStripMenuItem(t.MenuOpacity(p), null,
                (_, _) => SetOpacity(h, value)) { Checked = Math.Abs(opacity - p) < 5 });
        }
        return item;
    }

    private ToolStripMenuItem BuildLanguageMenu()
    {
        var menu = new ToolStripMenuItem(Lang.T.MenuLanguage);
        menu.DropDownItems.Add(new ToolStripMenuItem(Lang.T.MenuLanguageAutomatic, null,
            (_, _) => ChangeLanguage(null)) { Checked = _settings.Language == null });
        menu.DropDownItems.Add(new ToolStripSeparator());
        foreach (var lang in Lang.All)
        {
            string code = lang.Code;
            menu.DropDownItems.Add(new ToolStripMenuItem(lang.NativeName, null,
                (_, _) => ChangeLanguage(code)) { Checked = _settings.Language == code });
        }
        return menu;
    }

    private void ChangeLanguage(string? code)
    {
        _settings.Language = code;
        _settings.Save();
        Lang.Use(code);
        UpdateTrayText(); // the menu is rebuilt every time it opens
    }

    private ToolStripMenuItem DragOption(string text, DragModifier value) =>
        new(text, null, (_, _) => { _settings.DragModifier = value; _settings.Save(); })
        {
            Checked = _settings.DragModifier == value,
        };

    private void ShowHelp()
    {
        var t = Lang.T;
        static string Line(string keys, string what) => $"{keys}  —  {what}";

        var lines = new List<string>
        {
            Line("Ctrl+Alt+T", t.HelpTopmost),
            Line("Ctrl+Alt+↑ / ↓", t.HelpOpacityKeys),
            Line(t.HelpWheelShortcut, t.HelpOpacityWheel),
            Line("Ctrl+Alt+0", t.HelpOpacityReset),
            Line("Ctrl+Alt+C", t.HelpClickThrough),
            Line("Ctrl+Alt+Shift+C", t.HelpClickThroughAll),
            Line(PauseHotkey, t.HelpPause),
            "",
        };

        string? modifier = _settings.DragModifier switch
        {
            DragModifier.Alt => "Alt",
            DragModifier.Win => "Win",
            _ => null,
        };
        if (modifier == null)
        {
            lines.Add(t.HelpDragDisabled);
        }
        else
        {
            lines.Add(Line(t.HelpDragMoveShortcut(modifier), t.HelpDragMove));
            lines.Add(Line(t.HelpDragResizeShortcut(modifier), t.HelpDragResize));
        }
        lines.Add("");
        lines.Add(t.HelpFooter);

        MessageBox.Show(string.Join("\n", lines), t.HelpTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected override void ExitThreadCore()
    {
        RestoreAll();
        _mouse.Dispose();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _osd.Dispose();
        base.ExitThreadCore();
    }
}
