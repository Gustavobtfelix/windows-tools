# Testes

```powershell
dotnet test                                        # tudo
dotnet test --filter "Category!=Desktop"           # só unidade (sem abrir janelas)
dotnet test --filter "FullyQualifiedName~Mirror"   # um grupo
```

Rodam com o app aberto sem problema: não registram atalhos nem instalam hooks.
Abrem janelas de teste por alguns segundos na tela do usuário.

## Tipos

| Tipo | Onde | Exemplo |
| --- | --- | --- |
| Unidade | `OpacityMathTests`, `LocalizationTests` | contas puras; todo idioma tem todos os textos e a escolha automática de idioma |
| Integração (`[Trait("Category", "Desktop")]`) | `WindowManagerTests`, `MirrorTests` | abre uma janela real e confere o efeito no Windows |

## Infraestrutura

- **`tests/TestTarget`**: exe separado que abre uma janela com título único.
  `TestTarget.exe <título> winforms|wpf <x> <y> <largura> <altura> [corpo] [light|dark]`
  (`corpo` usa `|` como quebra de linha). A janela nunca rouba o foco ao abrir.
  Também é usada pelo gravador de demos (`tools/DemoRecorder`).
  Precisa ser outro processo porque `WindowManager.IsManageable` ignora janelas do próprio processo.
  O modo `wpf` reproduz apps que recusam `WS_EX_LAYERED` (como o Streamer.bot).
  O csproj dos testes compila e copia o `TestTarget.exe` para a pasta de saída.
- **`Helpers/TargetWindow`**: `TargetWindow.Open(Kind.WinForms | Kind.Wpf)` abre o alvo e
  devolve `Handle` e `Rect`; `Dispose` mata o processo. Sempre com `using`.
- **`Helpers/Sta`**: `Sta.Run(...)` executa código de Forms numa thread STA (necessário para
  `MirrorWindow`); `Sta.Pump(ms)` processa mensagens (faz os timers rodarem).
- `TestSetup` (module initializer) põe o processo de teste em DPI PerMonitorV2, como o app.
- Paralelismo desligado (`AssemblyInfo.cs`): testes mexem em topo/foco/posição.
- O projeto do app expõe os tipos internos com `InternalsVisibleTo("WindowsTools.Tests")`.

## Regras para novos testes

- Toda mudança de comportamento ganha teste. Bug corrigido → teste que falharia antes.
- Teste de integração: só em janelas do `TestTarget`. Nunca em janelas do usuário.
- Não simular teclado/mouse (`SendInput`, `keybd_event`). Chame o código diretamente
  (ex.: `mirror.ShowLive(activate: false)` em vez de clicar no espelho).
- Use `activate: false` / evite `SetForegroundWindow` nos testes para não roubar o foco do usuário.
- Para checar clique através: `WindowManager.RootWindowAt(ponto)` (equivale a `WindowFromPoint`).
- Deixe tudo como encontrou: `RestoreAll()`/`Remove()` no fim e `using` no alvo.

## O que não é testado automaticamente

- Atalhos globais e hook de mouse de ponta a ponta (exigiriam injetar input). A lógica que
  eles chamam (`TrayApp` → `WindowManager`/`MirrorManager`) é coberta indiretamente.
- Visual do OSD e do ícone. Validar com o usuário.
- Comportamento com apps específicos do usuário (ex.: Streamer.bot): validar com ele.
