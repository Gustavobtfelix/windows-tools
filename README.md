# Windows Tools

Pequeno app de bandeja que traz para o Windows recursos de janela que todo
gerenciador de janelas do Linux tem:

- **Sempre no topo**: fixa qualquer janela acima das outras.
- **Transparência**: deixa qualquer janela translúcida (10% a 100%).
- **Clicar através**: a janela fica só como visual e os cliques vão para o que está atrás.
- **Mover e redimensionar com Alt + arrastar**, clicando em qualquer ponto da janela.

## Veja como funciona

### Sempre no topo: `Ctrl+Alt+T`

Clique na janela e aperte `Ctrl+Alt+T`. Ela fica acima das outras, mesmo quando você clica em outra janela.

![Sempre no topo](assets/demos/sempre-no-topo.gif)

### Transparência: `Ctrl+Alt+↑` / `↓` ou `Ctrl+Alt` + roda do mouse

`Ctrl+Alt+↓` deixa a janela ativa mais transparente. Com `Ctrl+Alt` + roda do mouse, você
ajusta a janela que está embaixo do cursor. `Ctrl+Alt+0` volta ao normal.

![Transparência](assets/demos/transparencia.gif)

### Clicar através: `Ctrl+Alt+C`

A janela continua visível, mas o clique vai para o que está atrás dela. Ótimo para um chat
ou um vídeo por cima do que você está fazendo. `Ctrl+Alt+Shift+C` desliga em todas as janelas.

![Clicar através](assets/demos/clicar-atraves.gif)

### Mover e redimensionar: `Alt` + arrastar

Segure `Alt` e arraste com o botão **esquerdo** de qualquer ponto da janela para movê-la.
Com o botão **direito**, você redimensiona pelo canto mais próximo do cursor.

![Alt + arrastar](assets/demos/arrastar.gif)

## Download

Baixe a versão mais recente em **[Releases](https://github.com/Gustavobtfelix/windows-tools/releases/latest)**.
Não precisa instalar: é um arquivo só.

| Arquivo | Tamanho | Para quem |
| --- | --- | --- |
| `WindowsTools.exe` | ~50 MB | **Recomendado.** Roda em qualquer Windows 10/11 64 bits. |
| `WindowsTools-leve.exe` | ~200 KB | Quem já tem o [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). |

Na primeira vez, o Windows pode mostrar "O Windows protegeu o computador" (o app não é
assinado digitalmente). Clique em **Mais informações** → **Executar assim mesmo**.

## Como executar

O app não abre janela: ele fica rodando no ícone da bandeja, perto do relógio (se não
aparecer, clique na setinha **^** da barra de tarefas).

Dê dois cliques no exe baixado. Se você compilou o projeto, o exe fica em `dist\WindowsTools.exe`
e também dá para rodar pelo terminal, a partir da pasta do projeto:

```powershell
.\dist\WindowsTools.exe
```

O terminal fica livre na hora e o app continua rodando mesmo se você fechar o terminal.

Para rodar direto do código, sem gerar o exe (o terminal fica preso enquanto o app roda):

```powershell
dotnet run --project src\WindowsTools
```

### Abrir digitando só `wintools`

Rode uma vez, na pasta do projeto, para criar um comando no seu perfil do PowerShell:

```powershell
if (-not (Test-Path $PROFILE)) { New-Item -Force $PROFILE | Out-Null }
Add-Content $PROFILE "function wintools { & '$((Resolve-Path .\dist\WindowsTools.exe).Path)' }"
```

A partir do próximo terminal aberto, basta digitar `wintools`.

### Fechar

Use **Sair** no menu do ícone da bandeja (botão direito): assim todas as janelas
alteradas voltam ao normal. Fechar à força pelo terminal (`Stop-Process -Name WindowsTools`)
ou pelo Gerenciador de Tarefas deixa as janelas como estavam até serem fechadas.

## Atalhos

| Atalho | Ação |
| --- | --- |
| `Ctrl+Alt+T` | Liga/desliga "sempre no topo" na janela ativa |
| `Ctrl+Alt+↑` / `Ctrl+Alt+↓` | Aumenta/diminui a opacidade da janela ativa (10% por vez) |
| `Ctrl+Alt` + roda do mouse | Opacidade da janela **sob o cursor** (5% por vez) |
| `Ctrl+Alt+0` | Volta a opacidade para 100% |
| `Ctrl+Alt+C` | Liga/desliga **clicar através** na janela ativa |
| `Ctrl+Alt+Shift+C` | Desliga "clicar através" em **todas** as janelas |
| `Alt` + arrastar com o botão esquerdo | Move a janela sob o cursor |
| `Alt` + arrastar com o botão direito | Redimensiona pela borda/canto mais próximo do cursor |
| `Ctrl+Alt+Shift+T` | **Pausa/retoma** todos os atalhos acima (teclado e mouse) |

Com os atalhos pausados, as combinações voltam a funcionar normalmente nos outros
programas, e o ícone da bandeja fica cinza. A pausa também pode ser ligada pelo menu da bandeja.

Um aviso rápido aparece sobre a janela mostrando o que mudou.

### Clicar através

Deixa a janela só como visual: ela continua aparecendo, mas os cliques e a roda do
mouse passam para o que está atrás. Combina com "sempre no topo" e transparência:
fixe a janela (`Ctrl+Alt+T`), ajuste a opacidade (`Ctrl+Alt+↓`) e ligue `Ctrl+Alt+C`.

Como a janela não recebe mais cliques, para desligar use `Ctrl+Alt+Shift+C`, que
libera todas de uma vez. Também dá para ativá-la pela barra de tarefas ou pelo
Alt+Tab e apertar `Ctrl+Alt+C`, ou usar o menu da bandeja.

Clique com o botão direito no ícone da bandeja para:

- **Janelas abertas**: fixar no topo ou escolher a opacidade de qualquer janela, só com o mouse
  (as fixadas aparecem marcadas, e as translúcidas mostram a porcentagem);
- **Restaurar todas as janelas**: desfaz tudo;
- **Mover/redimensionar com**: `Alt`, `Win` ou desativado. Use `Win` se o Alt+clique
  atrapalhar algum programa (no VS Code, por exemplo, Alt+clique cria múltiplos cursores);
- **Idioma (Language)**: automático (segue o idioma do Windows) ou escolhido manualmente;
- **Iniciar com o Windows**.

Ao sair, todas as janelas alteradas voltam ao normal.

### Modo espelho (apps que recusam transparência)

Alguns apps bloqueiam transparência e clicar através, como apps feitos em WPF
(o Streamer.bot, por exemplo). Nesses casos o Windows Tools liga o **modo espelho**
sozinho: ele mostra uma cópia ao vivo da janela (a mesma tecnologia das miniaturas da
barra de tarefas) numa janela própria, onde opacidade, sempre no topo e clicar através
funcionam. A janela original vai para fora da tela enquanto o espelho estiver ligado.

![Modo espelho](assets/demos/modo-espelho.gif)

- O app sempre tenta a transparência normal primeiro; o espelho só entra se ela falhar.
- Os atalhos são os mesmos; o aviso na tela mostra "modo espelho".
- **Para usar o app**, clique no espelho (ou vá até ele com Alt+Tab ou pela barra de
  tarefas): a janela real volta para o mesmo lugar, opaca, e funciona normalmente
  (arrastar, digitar, clicar). Ao clicar em outra janela, o espelho volta com a opacidade escolhida.
- Usar um atalho de opacidade ou clicar através com a janela real na tela traz o espelho de volta na hora.
- Com clicar através ligado o espelho não recebe cliques: use Alt+Tab ou a barra de tarefas.
- `Ctrl+Alt+0` (com clicar através desligado) desliga o espelho de vez.
- Dá para mover e redimensionar o espelho com Alt + arrastar (com clicar através desligado).
- Se a janela original for fechada, o espelho some sozinho.

## Idiomas

Disponível em **inglês** e **português (Brasil)**. O app usa o idioma do Windows
automaticamente (se não houver tradução, usa inglês). Para trocar: botão direito no ícone →
**Idioma (Language)**.

### Quer traduzir para o seu idioma?

Todos os textos do app ficam em [`src/WindowsTools/Localization/`](src/WindowsTools/Localization/):

1. Copie `Languages/English.cs` para um arquivo novo, por exemplo `Languages/Spanish.cs`,
   renomeie a classe (`Spanish`) e traduza os textos entre aspas.
2. Registre o idioma em `Lang.cs`, na lista `All`:
   `new("es", "Español", Spanish.Texts),`
3. Rode `dotnet test`. Se faltar algum texto, o projeto nem compila, e os testes confirmam
   que nenhum ficou vazio.

Atalhos como `Ctrl+Alt+T` não são traduzidos. Mais detalhes em
[docs/localization.md](docs/localization.md).

## Como compilar

Requer o [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
.\build.ps1                 # dist\WindowsTools.exe (precisa do .NET 10 Desktop Runtime)
.\build.ps1 -SelfContained  # exe independente, roda em qualquer Windows x64
.\build.ps1 -Release        # os dois exes do Release em dist\release\
```

Ou, para desenvolver: `dotnet run --project src\WindowsTools`.

## Testes

```powershell
dotnet test                               # todos os testes
dotnet test --filter "Category!=Desktop"  # só os rápidos, sem abrir janelas
```

Os testes de integração abrem janelas de teste por alguns segundos e conferem o efeito
de verdade no Windows (transparência, topo, clicar através, modo espelho). Eles não mexem
nas suas janelas e podem rodar com o app aberto.

## Limitações

- Janelas de programas abertos **como administrador** não podem ser alteradas por um
  programa comum (regra de segurança do Windows). Para controlá-las, execute o
  Windows Tools como administrador.
- Janelas que recusam transparência usam o modo espelho (veja acima), que não permite
  interagir com o app enquanto estiver ligado.
- Se o app for encerrado à força (pelo Gerenciador de Tarefas), as janelas ficam
  como estavam até serem fechadas.
