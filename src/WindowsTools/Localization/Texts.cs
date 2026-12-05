namespace WindowsTools.Localization;

/// <summary>
/// Every piece of text the user can see in the app.
///
/// To translate the app, create a file in <c>Localization/Languages/</c> that fills in all of
/// these properties (they are <c>required</c>, so a missing one is a build error) and register
/// it in <see cref="Lang.All"/>. See docs/localization.md.
///
/// Parameterized texts are functions, so each language can order words as it needs.
/// Keyboard shortcuts (e.g. "Ctrl+Alt+T") are passed in or written literally: they are the same
/// in every language.
/// </summary>
internal sealed class Texts
{
    // ---------- General ----------

    /// <summary>Shown when the app is started a second time.</summary>
    public required string AlreadyRunning { get; init; }

    /// <summary>Tray icon tooltip while shortcuts are paused.</summary>
    public required string TrayTooltipPaused { get; init; }

    /// <summary>Balloon shown at startup.</summary>
    public required string StartupTitle { get; init; }
    public required string StartupBody { get; init; }

    /// <summary>Startup warning. Argument: list of shortcuts, e.g. "Ctrl+Alt+T, Ctrl+Alt+C".</summary>
    public required Func<string, string> HotkeysTakenAtStartup { get; init; }
    public required string MouseFeaturesFailed { get; init; }

    // ---------- On-screen messages ----------

    public required string HotkeysEnabled { get; init; }
    public required string HotkeysPaused { get; init; }
    /// <summary>Argument: list of shortcuts another program took while paused.</summary>
    public required Func<string, string> HotkeysTaken { get; init; }
    /// <summary>Argument: the pause shortcut.</summary>
    public required Func<string, string> PressToPause { get; init; }
    /// <summary>Argument: the pause shortcut.</summary>
    public required Func<string, string> PressToResume { get; init; }

    public required string TopmostOn { get; init; }
    public required string TopmostOff { get; init; }

    /// <summary>Argument: opacity in percent.</summary>
    public required Func<int, string> Opacity { get; init; }

    public required string ClickThroughOn { get; init; }
    public required string ClickThroughOff { get; init; }
    /// <summary>Hint shown when click-through is turned on.</summary>
    public required string ClickThroughDisableAllHint { get; init; }
    /// <summary>Argument: how many windows receive clicks again.</summary>
    public required Func<int, string> WindowsReceiveClicksAgain { get; init; }

    /// <summary>Hint shown while a window is in mirror mode.</summary>
    public required string MirrorHint { get; init; }
    /// <summary>Hint shown when click-through is turned on in mirror mode.</summary>
    public required string MirrorClickThroughHint { get; init; }
    public required string MirrorOff { get; init; }

    public required string ChangeNotAllowed { get; init; }

    // ---------- Tray menu ----------

    public required string MenuOpenWindows { get; init; }
    public required string MenuNoWindows { get; init; }
    /// <summary>Argument: how many windows were changed.</summary>
    public required Func<int, string> MenuRestoreAll { get; init; }
    public required string MenuPauseShortcuts { get; init; }
    public required string MenuDragWith { get; init; }
    public required string MenuDragAlt { get; init; }
    public required string MenuDragWin { get; init; }
    public required string MenuDragDisabled { get; init; }
    public required string MenuStartWithWindows { get; init; }
    /// <summary>Keep the English word "Language" in it, so anyone can find it.</summary>
    public required string MenuLanguage { get; init; }
    public required string MenuLanguageAutomatic { get; init; }
    public required string MenuShortcuts { get; init; }
    public required string MenuExit { get; init; }

    // Per-window submenu
    public required string MenuTopmost { get; init; }
    public required string MenuClickThrough { get; init; }
    /// <summary>Argument: opacity in percent.</summary>
    public required Func<int, string> MenuOpacity { get; init; }
    /// <summary>Tags shown after a window title in the list.</summary>
    public required string TagClickThrough { get; init; }
    public required string TagMirror { get; init; }

    // ---------- Shortcuts help dialog ----------

    public required string HelpTitle { get; init; }
    public required string HelpTopmost { get; init; }
    public required string HelpOpacityKeys { get; init; }
    /// <summary>Name of the "Ctrl+Alt + mouse wheel" shortcut.</summary>
    public required string HelpWheelShortcut { get; init; }
    public required string HelpOpacityWheel { get; init; }
    public required string HelpOpacityReset { get; init; }
    public required string HelpClickThrough { get; init; }
    public required string HelpClickThroughAll { get; init; }
    public required string HelpPause { get; init; }
    /// <summary>Argument: the drag modifier key ("Alt" or "Win"). Returns the shortcut name.</summary>
    public required Func<string, string> HelpDragMoveShortcut { get; init; }
    public required string HelpDragMove { get; init; }
    /// <summary>Argument: the drag modifier key ("Alt" or "Win"). Returns the shortcut name.</summary>
    public required Func<string, string> HelpDragResizeShortcut { get; init; }
    public required string HelpDragResize { get; init; }
    public required string HelpDragDisabled { get; init; }
    public required string HelpFooter { get; init; }
}
