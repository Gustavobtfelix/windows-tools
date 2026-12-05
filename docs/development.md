# Desenvolvimento

## Ambiente

- Windows 11, .NET 10 SDK, PowerShell 5.1 (também há Git Bash).
- App: `net10.0-windows`, WinForms, `ApplicationHighDpiMode=PerMonitorV2`, `Nullable` e
  `ImplicitUsings` ligados. Warning `SYSLIB1054` (sugestão de `LibraryImport`) silenciado.

## Comandos

```powershell
dotnet build                          # compila tudo (solution WindowsTools.slnx) em bin/
dotnet test                           # testes (veja testing.md)
dotnet run --project src\WindowsTools # roda do código (terminal fica preso)
.\build.ps1                           # publica dist\WindowsTools.exe (arquivo único, ~200 KB)
.\build.ps1 -SelfContained            # exe que não exige o .NET instalado (bem maior)
```

Meta: build com **0 avisos e 0 erros**.

## App em execução

O usuário costuma deixar `dist\WindowsTools.exe` aberto.

- `dotnet build`/`dotnet test` não conflitam (saída em `bin/`).
- `.\build.ps1` **falha** se o exe estiver aberto (arquivo em uso). Verifique antes:
  `Get-Process WindowsTools -ErrorAction SilentlyContinue`.
- Se estiver aberto, peça ao usuário para fechar pelo menu **Sair** (restaura as janelas).
  Nunca `Stop-Process`: deixaria janelas no topo, transparentes ou fora da tela (espelho).
- Depois de publicar: `Start-Process .\dist\WindowsTools.exe` (se o usuário quiser).

## Checklist de uma mudança

1. Ler `docs/` relevante.
2. Implementar (P/Invoke novo vai em `Native.cs`).
3. Teste novo/ajustado; `dotnet build` (0 avisos) e `dotnet test` verdes.
4. Atualizar `docs/` (IA) e, se o usuário for afetado, `README.md` + `TrayApp.ShowHelp()`.
   Texto novo na interface → `Localization/` em todos os idiomas (`docs/localization.md`).
5. Publicar só se o usuário quiser testar: checar se o app está aberto antes.
6. Commit/push só quando o usuário pedir (veja regras de Git no `CLAUDE.md`).

## Investigando janelas de outros apps

Scripts de investigação vão para o scratchpad, não para o repositório. Leia o estado
(estilos, classe, processo, elevação) sem alterar. Se precisar testar uma alteração na janela
real do usuário, explique antes e reverta no mesmo script.

## Releases

Para distribuir: `.\build.ps1` e anexar `dist\WindowsTools.exe` a um GitHub Release
(`gh release create vX.Y.Z dist\WindowsTools.exe`). Atualize `<Version>` no csproj do app.
