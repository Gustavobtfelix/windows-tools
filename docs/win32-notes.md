# Notas de Win32 (pegadinhas aprendidas)

Registre aqui todo comportamento não óbvio do Windows descoberto durante o desenvolvimento.

## Estilos de janela

- **Janela `WS_EX_LAYERED` sem `SetLayeredWindowAttributes` fica invisível.** Ao ligar o
  estilo, chame logo `SetLayeredWindowAttributes(h, 0, 255, LWA_ALPHA)`.
- **`WS_EX_TRANSPARENT` só deixa o clique passar se a janela também for `WS_EX_LAYERED`.**
- **`GetLayeredWindowAttributes` falha** se a janela usa `UpdateLayeredWindow` (alfa por pixel)
  ou se nunca chamou `SetLayeredWindowAttributes`. Nesses casos não mexemos (quebraria a janela).
- **Apps WPF desfazem `WS_EX_LAYERED` aplicado de fora** (ex.: Streamer.bot, classe
  `HwndWrapper[...]`). `SetWindowLongPtr` "funciona", mas o estilo lido em seguida volta ao
  original. Sempre **releia o estilo** depois de alterar para detectar isso → modo espelho.
- `SetWindowLongPtr(GWL_EXSTYLE)` funciona em janelas de outros processos (mesmo nível de
  integridade). `GetWindowLongPtrW` não existe em 32 bits (`Native.GetExStyle` trata).

## Permissões

- **UIPI**: um processo comum não altera janelas de processos elevados (administrador). As
  chamadas falham em silêncio — confira o resultado (ex.: `IsTopmost` depois do `SetWindowPos`).

## Sempre no topo

- `SetWindowPos(h, HWND_TOPMOST/NOTOPMOST, ..., SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE)`;
  estado em `WS_EX_TOPMOST`.
- `SetWindowPos(A, B, ...)` com `B` topmost **torna A topmost**. Usado no espelho de propósito
  (original entra logo abaixo do espelho), então espelho e original precisam ter o mesmo estado de topo.

## Hooks e atalhos

- `WH_MOUSE_LL`: o Windows remove o hook em silêncio se o callback demorar
  (`LowLevelHooksTimeout`). Nada pesado no callback; nunca deixe exceção escapar.
- Guarde o delegate do hook num campo (senão o GC coleta e o app quebra).
- **Alt sozinho abre o menu do app; Win sozinho abre o Iniciar.** Ao usar Alt/Win + clique,
  injete uma tecla sem uso (`VK 0xE8`) entre o pressionar e o soltar (mesmo truque do AutoHotkey).
- `RegisterHotKey` com `MOD_NOREPEAT` para ações liga/desliga; sem ele para opacidade (repetir segurando).
- `Ctrl+Alt` = AltGr em layouts como ABNT2. Evite combinações que produzem caracteres
  (`Ctrl+Alt+=` é `§`, `Ctrl+Alt+Q` é `/`). T, C, 0, setas são seguros.
- `WindowFromPoint` ignora janelas layered + transparentes (por isso a roda do mouse
  atravessa janelas com clicar através).

## DWM / espelho

- `DwmRegisterThumbnail` funciona com a original fora da tela (não minimizada). Minimizada não renderiza.
- `DWMWA_EXTENDED_FRAME_BOUNDS` dá a área visível; `GetWindowRect` inclui bordas invisíveis
  de redimensionamento (~7 px) em janelas comuns no Windows 10/11.
- Fundo transparente de janela própria: `DwmExtendFrameIntoClientArea` com margens -1 e
  `BackColor` preto; a miniatura aparece por cima.
- `DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND` arredonda cantos de janela sem borda no Windows 11.
- Risco conhecido: conteúdo Chromium/WebView2 pode parar de renderizar quando a janela é
  considerada "oculta" (fora da tela). Não confirmado no Streamer.bot.

## DPI

- O app é PerMonitorV2: coordenadas sempre em pixels físicos. Processos de teste e
  ferramentas precisam do mesmo modo (`SetProcessDpiAwarenessContext(-4)`), senão
  `GetWindowRect` devolve coordenadas virtualizadas.

## Ferramentas (scripts de investigação)

- Em PowerShell, saída escrita dentro do callback de `EnumWindows` se perde: junte numa lista
  e imprima depois.
- `dotnet run arquivo.cs` (app de arquivo único do .NET 10) usa `PublishAot=true` por padrão,
  incompatível com WinForms: adicione `#:property PublishAot=false`.
- `Graphics.CopyFromScreen` não aceita `CopyPixelOperation.CaptureBlt` combinado (lança exceção).
