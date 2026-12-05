namespace WindowsTools.Localization.Languages;

/// <summary>Português (Brasil).</summary>
internal static class PortugueseBrazil
{
    public static readonly Texts Texts = new()
    {
        // ---------- General ----------
        AlreadyRunning = "O Windows Tools já está em execução (veja o ícone na bandeja).",
        TrayTooltipPaused = "Windows Tools (pausado)",
        StartupTitle = "Windows Tools está ativo",
        StartupBody = "Ctrl+Alt+T fixa a janela no topo. Clique com o botão direito no ícone para mais opções.",
        HotkeysTakenAtStartup = keys => $"Atalhos em uso por outro programa: {keys}.",
        MouseFeaturesFailed = "Não foi possível ativar os recursos de mouse.",

        // ---------- On-screen messages ----------
        HotkeysEnabled = "Atalhos ativados",
        HotkeysPaused = "Atalhos pausados",
        HotkeysTaken = keys => $"Em uso por outro programa: {keys}",
        PressToPause = key => $"{key} para pausar",
        PressToResume = key => $"{key} para reativar",
        TopmostOn = "Sempre no topo: ativado",
        TopmostOff = "Sempre no topo: desativado",
        Opacity = p => $"Opacidade: {p}%",
        ClickThroughOn = "Clicar através: ativado",
        ClickThroughOff = "Clicar através: desativado",
        ClickThroughDisableAllHint = "Ctrl+Alt+Shift+C desativa em todas as janelas",
        WindowsReceiveClicksAgain = n => n == 1
            ? "1 janela voltou a receber cliques"
            : $"{n} janelas voltaram a receber cliques",
        MirrorHint = "modo espelho · Ctrl+Alt+0 volta ao normal",
        MirrorClickThroughHint = "modo espelho · Ctrl+Alt+Shift+C desativa",
        MirrorOff = "modo espelho desligado",
        ChangeNotAllowed = "Esta janela não permite a alteração",

        // ---------- Tray menu ----------
        MenuOpenWindows = "Janelas abertas",
        MenuNoWindows = "(nenhuma)",
        MenuRestoreAll = n => $"Restaurar todas as janelas ({n})",
        MenuPauseShortcuts = "Pausar atalhos",
        MenuDragWith = "Mover/redimensionar com",
        MenuDragAlt = "Alt + arrastar",
        MenuDragWin = "Win + arrastar",
        MenuDragDisabled = "Desativado",
        MenuStartWithWindows = "Iniciar com o Windows",
        MenuLanguage = "Idioma (Language)",
        MenuLanguageAutomatic = "Automático (idioma do Windows)",
        MenuShortcuts = "Atalhos...",
        MenuExit = "Sair",
        MenuTopmost = "Sempre no topo",
        MenuClickThrough = "Clicar através",
        MenuOpacity = p => $"Opacidade {p}%",
        TagClickThrough = "clicar através",
        TagMirror = "espelho",

        // ---------- Shortcuts help dialog ----------
        HelpTitle = "Windows Tools — atalhos",
        HelpTopmost = "sempre no topo (liga/desliga)",
        HelpOpacityKeys = "mais / menos opaca (janela ativa)",
        HelpWheelShortcut = "Ctrl+Alt+roda do mouse",
        HelpOpacityWheel = "opacidade da janela sob o cursor",
        HelpOpacityReset = "opacidade 100%",
        HelpClickThrough = "clicar através da janela ativa (liga/desliga)",
        HelpClickThroughAll = "desliga clicar através em todas as janelas",
        HelpPause = "pausa/retoma todos os atalhos",
        HelpDragMoveShortcut = key => $"{key} + arrastar (botão esquerdo)",
        HelpDragMove = "move a janela sob o cursor",
        HelpDragResizeShortcut = key => $"{key} + arrastar (botão direito)",
        HelpDragResize = "redimensiona pela borda/canto mais próximo",
        HelpDragDisabled = "Mover/redimensionar com o mouse: desativado (ative no menu da bandeja).",
        HelpFooter = "Pelo menu da bandeja (botão direito no ícone) você também pode\n" +
                     "fixar e mudar a opacidade de qualquer janela aberta.\n\n" +
                     "Ao sair, todas as janelas voltam ao normal.",
    };
}
