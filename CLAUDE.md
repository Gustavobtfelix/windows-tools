# CLAUDE.md

Windows Tools é um app de bandeja para Windows (C#/.NET 10, WinForms + Win32) que adiciona
recursos de janela do Linux: sempre no topo, transparência, clicar através, mover/redimensionar
com Alt + arrastar e o "modo espelho" para apps que recusam transparência.

## Antes de mexer: leia `docs/`

| Arquivo | Quando ler |
| --- | --- |
| [docs/overview.md](docs/overview.md) | Sempre: o que o app faz, atalhos, decisões de produto |
| [docs/architecture.md](docs/architecture.md) | Antes de mudar código: arquivos, responsabilidades, fluxos |
| [docs/win32-notes.md](docs/win32-notes.md) | Antes de mexer em P/Invoke, estilos de janela, hooks, DWM |
| [docs/testing.md](docs/testing.md) | Antes de escrever ou rodar testes |
| [docs/localization.md](docs/localization.md) | Antes de criar ou mudar qualquer texto que o usuário vê |
| [docs/development.md](docs/development.md) | Build, publicação, app em execução, ambiente |

`README.md` é para **humanos** (usuários). `docs/` é para **a IA** entender o projeto.

## Regras

### Documentação: sempre atualizar junto com o código
- Toda mudança de comportamento, atalho, arquivo ou decisão atualiza `docs/` no mesmo trabalho.
- Mudou algo que o usuário vê (atalho, menu, aviso, limitação)? Atualize também o `README.md`
  e o texto de ajuda em `TrayApp.ShowHelp()` (textos em `Localization/`, em todos os idiomas).
  Se aparecer nos GIFs do README, regrave-os (`tools\record-demos.ps1`, veja `docs/development.md`).
- Aprendeu algo não óbvio sobre o Win32/Windows (um "pega", um comportamento estranho)?
  Registre em `docs/win32-notes.md`.

### Testes: toda mudança vem com teste
- Lógica pura → teste de unidade. Comportamento em janelas → teste de integração com o
  `TestTarget` (veja `docs/testing.md`).
- Rode `dotnet test` antes de dizer que terminou. Build com **0 avisos**.
- Testes nunca simulam teclado/mouse nem mexem em janelas do usuário: usam só janelas do `TestTarget`.

### O app pode estar rodando
- Antes de publicar (`.\build.ps1`), verifique: `Get-Process WindowsTools -ErrorAction SilentlyContinue`.
- Se estiver rodando, **peça ao usuário para fechar pelo menu "Sair"** e espere a confirmação.
  **Nunca** use `Stop-Process`: fechar à força deixa as janelas do usuário alteradas
  (no topo, transparentes, fora da tela por causa do espelho).
- Editar código, `dotnet build` e `dotnet test` podem ser feitos com o app aberto
  (compilam em `bin/`, não em `dist/`).
- Depois de publicar, ofereça abrir a versão nova (`Start-Process .\dist\WindowsTools.exe`).

### Segurança com a área de trabalho do usuário
- Não injete teclas/cliques (`keybd_event`, `SendInput`, `SendKeys`) para testar.
- Não altere janelas reais do usuário sem pedir. Se precisar investigar uma janela dele,
  só leia o estado; qualquer mudança deve ser revertida no mesmo script.

### Git e GitHub
- Não faça commit nem push sem o usuário pedir.
- Trabalhe em branch (`feat/...`, `fix/...`, `docs/...`), nunca direto na `main` para mudanças grandes.
- Commits pequenos, em português, no formato Conventional Commits:
  `feat: ...`, `fix: ...`, `docs: ...`, `test: ...`, `refactor: ...`, `chore: ...`.
- Antes do commit: `dotnet build` sem avisos e `dotnet test` verde.
- Nunca versionar `bin/`, `obj/`, `dist/`, `TestResults/` (já estão no `.gitignore`).
  O exe vai para o usuário via **GitHub Releases**, não pelo repositório.
- PR: descreva o quê, por quê e como foi testado; inclua atualização de docs.
- Use `gh` para operações no GitHub. Nunca `push --force` na `main`.

### Código
- **Idiomas:**
  - **Código em inglês**: identificadores, comentários, XML docs (`/// <summary>`), nomes de
    testes e mensagens de exceção/log.
  - **Documentação em português (Brasil)**: `README.md`, `docs/`, `CLAUDE.md`.
  - **Textos que o usuário vê no app** (menu, avisos na tela, ajuda, balões): app multilíngue.
    **Nunca** escreva esses textos direto no código. Eles ficam em `Localization/`: adicione a
    propriedade em `Texts.cs` e preencha em **todos** os idiomas de `Localization/Languages/`
    (veja `docs/localization.md`).
- Toda chamada Win32 fica em `Native.cs`.
- O hook de mouse precisa ser rápido (o Windows remove hooks lentos): nada de UI dentro
  do callback; poste para a thread de UI (`SynchronizationContext.Post`).
- Toda alteração em janela de outro processo precisa ser reversível e registrada
  (`WindowManager` guarda o estado original; `RestoreAll` desfaz tudo ao sair).
