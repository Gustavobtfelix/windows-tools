namespace WindowsTools.Localization.Languages;

/// <summary>English. Also the fallback for languages without a translation.</summary>
internal static class English
{
    public static readonly Texts Texts = new()
    {
        // ---------- General ----------
        AlreadyRunning = "Windows Tools is already running (look for the icon in the system tray).",
        TrayTooltipPaused = "Windows Tools (paused)",
        StartupTitle = "Windows Tools is running",
        StartupBody = "Ctrl+Alt+T keeps a window on top. Right-click the tray icon for more options.",
        HotkeysTakenAtStartup = keys => $"Shortcuts already used by another program: {keys}.",
        MouseFeaturesFailed = "Could not enable the mouse features.",

        // ---------- On-screen messages ----------
        HotkeysEnabled = "Shortcuts enabled",
        HotkeysPaused = "Shortcuts paused",
        HotkeysTaken = keys => $"Used by another program: {keys}",
        PressToPause = key => $"{key} to pause",
        PressToResume = key => $"{key} to resume",
        TopmostOn = "Always on top: on",
        TopmostOff = "Always on top: off",
        Opacity = p => $"Opacity: {p}%",
        ClickThroughOn = "Click-through: on",
        ClickThroughOff = "Click-through: off",
        ClickThroughDisableAllHint = "Ctrl+Alt+Shift+C turns it off on all windows",
        WindowsReceiveClicksAgain = n => n == 1
            ? "1 window receives clicks again"
            : $"{n} windows receive clicks again",
        MirrorHint = "mirror mode · Ctrl+Alt+0 back to normal",
        MirrorClickThroughHint = "mirror mode · Ctrl+Alt+Shift+C turns it off",
        MirrorOff = "mirror mode off",
        ChangeNotAllowed = "This window does not allow the change",

        // ---------- Tray menu ----------
        MenuOpenWindows = "Open windows",
        MenuNoWindows = "(none)",
        MenuRestoreAll = n => $"Restore all windows ({n})",
        MenuPauseShortcuts = "Pause shortcuts",
        MenuDragWith = "Move/resize with",
        MenuDragAlt = "Alt + drag",
        MenuDragWin = "Win + drag",
        MenuDragDisabled = "Disabled",
        MenuStartWithWindows = "Start with Windows",
        MenuLanguage = "Language",
        MenuLanguageAutomatic = "Automatic (Windows language)",
        MenuShortcuts = "Shortcuts...",
        MenuExit = "Exit",
        MenuTopmost = "Always on top",
        MenuClickThrough = "Click-through",
        MenuOpacity = p => $"Opacity {p}%",
        TagClickThrough = "click-through",
        TagMirror = "mirror",

        // ---------- Shortcuts help dialog ----------
        HelpTitle = "Windows Tools — shortcuts",
        HelpTopmost = "always on top (on/off)",
        HelpOpacityKeys = "more / less opaque (active window)",
        HelpWheelShortcut = "Ctrl+Alt+mouse wheel",
        HelpOpacityWheel = "opacity of the window under the cursor",
        HelpOpacityReset = "opacity 100%",
        HelpClickThrough = "click-through on the active window (on/off)",
        HelpClickThroughAll = "turn click-through off on all windows",
        HelpPause = "pause/resume all shortcuts",
        HelpDragMoveShortcut = key => $"{key} + drag (left button)",
        HelpDragMove = "move the window under the cursor",
        HelpDragResizeShortcut = key => $"{key} + drag (right button)",
        HelpDragResize = "resize from the nearest edge/corner",
        HelpDragDisabled = "Move/resize with the mouse: disabled (enable it in the tray menu).",
        HelpFooter = "From the tray menu (right-click the icon) you can also\n" +
                     "pin and change the opacity of any open window.\n\n" +
                     "On exit, every window goes back to normal.",
    };
}
