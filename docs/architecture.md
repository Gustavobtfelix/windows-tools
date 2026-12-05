# Arquitetura

## Estrutura

```
WindowsTools.slnx
build.ps1                      publica dist\WindowsTools.exe
src/WindowsTools/              o app
tests/WindowsTools.Tests/      testes xUnit (unidade + integração)
tests/TestTarget/              janela alvo dos testes de integração e das demos (WinForms ou WPF)
tools/DemoRecorder/            grava os GIFs do README (usa as classes do app)
tools/record-demos.ps1         roda o gravador e converte os quadros em GIF (ffmpeg)
assets/demos/                  GIFs usados no README
docs/                          documentação para a IA
README.md                      documentação para humanos
```

## Arquivos do app (`src/WindowsTools/`)

| Arquivo | Responsabilidade |
| --- | --- |
| `Program.cs` | Entrada: define o idioma (`Lang.Use`), mutex de instância única, `Application.Run(new TrayApp())` |
| `TrayApp.cs` | `ApplicationContext` central: registra atalhos, cria hook, monta menu, **todas as ações** (topo, opacidade, clicar através, pausa), decide quando usar o espelho, limpeza ao sair |
| `WindowManager.cs` | Aplica topo/opacidade/clicar através em janelas de **outros processos** e guarda o estado original de cada uma (`State`) para desfazer. Também: filtro de janelas manipuláveis, lista de janelas do Alt+Tab |
| `MirrorWindow.cs` | Uma janela espelho (miniatura DWM) + estados "espelho" e "ao vivo" |
| `MirrorManager.cs` | Dicionário original → espelho; `Resolve(hwnd)` traduz espelho → original |
| `MouseHook.cs` | Hook `WH_MOUSE_LL`: modificador + arrastar (mover/redimensionar), `Ctrl+Alt` + roda (opacidade) |
| `HotkeyManager.cs` | `RegisterHotKey` numa janela só de mensagens; pausa/retoma atalhos pausáveis |
| `Osd.cs` | Aviso na tela (form sem borda, sem foco, clicável através) |
| `OpacityMath.cs` | Contas de opacidade (passo, arredondamento, % ↔ alfa) — testável |
| `Settings.cs` | Preferências no registro (`DragModifier`, `Language`, iniciar com o Windows) |
| `Localization/` | Todos os textos da interface: `Texts.cs` (contrato), `Lang.cs` (idiomas e escolha), `Languages/*.cs` (um arquivo por idioma). Veja `localization.md` |
| `AppIcon.cs` | Desenha o ícone da bandeja em tempo de execução (azul ativo, cinza pausado) |
| `Native.cs` | **Todas** as declarações P/Invoke e constantes Win32 |

## Fluxo de uma ação

```
Atalho (HotkeyManager.WndProc) ─┐
Roda do mouse (MouseHook → Post)├─► TrayApp.Ação(hwnd)
Menu da bandeja ────────────────┘        │
                                         ├─ _mirrors.Resolve(hwnd)  (espelho → original)
                                         ├─ já tem espelho? → altera o espelho
                                         ├─ senão → WindowManager (jeito normal)
                                         │     └─ falhou e é opacidade/clicar através?
                                         │            → MirrorManager.Create (modo espelho)
                                         └─ Osd.ShowMessage(...) sobre a janela visível
```

`TrayApp.Visible(h)` escolhe onde mostrar o aviso: o espelho (se estiver no modo espelho)
ou a própria janela.

## Estado em `WindowManager`

Por janela (`State`): `TopmostByUs`, `ClickThroughByUs`, `OpacityChanged`, `LayerPrepared`,
`LayeredByUs`, e os atributos originais (`OrigKey/OrigAlpha/OrigFlags`) quando a janela já era
layered antes. Opacidade e clicar através **dividem** o `WS_EX_LAYERED`:
`PrepareLayer` liga, `ReleaseLayerIfUnused` só desliga quando nenhum dos dois precisa mais.

## Modo espelho (`MirrorWindow`)

- Janela própria: `WS_EX_LAYERED | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`, fundo "vidro"
  (`DwmExtendFrameIntoClientArea(-1)`), miniatura `DwmRegisterThumbnail` com a opacidade.
- Clicar através do espelho = `WS_EX_TRANSPARENT` no espelho.
- `_insL/_insT/_insR/_insB`: diferença entre `GetWindowRect` e a área visível
  (`DWMWA_EXTENDED_FRAME_BOUNDS`), para o espelho cobrir só a parte visível.
- Original "escondida" = movida para `VirtualScreen.Right + 100`.
- Timer de 100 ms: original fechada → `SourceLost`; foco virou para a original (transição) →
  `ShowLive`; ao vivo e perdeu o foco → `ShowMirror`; acompanha tamanho, título e topo.
- `_lastForeground` evita que a criação do espelho (feita com a original em foco) já entre "ao vivo".
- `Release(restoreSource)`: devolve a original ao lugar do espelho (se não estiver ao vivo).

## Threads

Tudo roda na thread de UI (STA) do WinForms. O callback do hook de mouse roda nessa mesma
thread (hooks LL são chamados na thread que os instalou), mas precisa retornar rápido: ações
com UI são postadas (`SynchronizationContext.Post`); só o mover/redimensionar é feito direto,
com `SWP_ASYNCWINDOWPOS` e no máximo uma atualização a cada 8 ms.

## Ao sair (`ExitThreadCore`)

`RestoreAll()` (espelhos devolvem as originais; `WindowManager` desfaz topo, opacidade e
clicar através) → remove hook → libera atalhos → remove ícone.
