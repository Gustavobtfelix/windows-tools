# Visão geral

## O que é

App de bandeja (system tray) para Windows 10/11 que traz recursos de gerenciamento de janela
comuns no Linux e ausentes no Windows. Não tem janela principal: roda em segundo plano com um
ícone na bandeja, atalhos globais e um hook de mouse.

Usuário principal: o dono do repositório (brasileiro, desenvolvedor, usa VS Code e
Streamer.bot). Interface multilíngue (inglês e português; outros idiomas podem ser adicionados).

## Recursos e atalhos

| Atalho | Ação | Alvo |
| --- | --- | --- |
| `Ctrl+Alt+T` | Sempre no topo (liga/desliga) | janela ativa |
| `Ctrl+Alt+↑` / `↓` | Opacidade ±10% | janela ativa |
| `Ctrl+Alt` + roda do mouse | Opacidade ±5% | janela sob o cursor |
| `Ctrl+Alt+0` (ou Num0) | Opacidade 100% | janela ativa |
| `Ctrl+Alt+C` | Clicar através (liga/desliga) | janela ativa |
| `Ctrl+Alt+Shift+C` | Desliga clicar através em todas | todas |
| `Alt` + arrastar (esquerdo) | Move | janela sob o cursor |
| `Alt` + arrastar (direito) | Redimensiona pelo terço mais próximo (borda/canto) | janela sob o cursor |
| `Ctrl+Alt+Shift+T` | Pausa/retoma todos os atalhos acima (teclado e mouse) | — |

- O modificador de arrastar é configurável no menu: Alt (padrão), Win ou desativado
  (Alt+clique conflita com o VS Code, que usa Alt+clique para multicursor).
- Opacidade mínima: 10% (para a janela nunca sumir).
- O atalho de pausa nunca é pausado (senão não daria para reativar).

### Menu da bandeja
Janelas abertas (por janela: sempre no topo, clicar através, opacidade 100–20%), Restaurar
todas as janelas, Pausar atalhos, Mover/redimensionar com (Alt/Win/Desativado), Idioma
(Automático/English/Português), Iniciar com o Windows, Atalhos... (ajuda), Sair.

### Idiomas
Inglês e português (Brasil). Automático pelo idioma do Windows (sem tradução → inglês) ou
escolhido no menu. Detalhes em `localization.md`.

### Aviso na tela (OSD)
Cada ação mostra um aviso rápido centralizado sobre a janela alvo (não rouba foco, não recebe
cliques), com barra de progresso quando é opacidade.

## Modo espelho

Alguns apps recusam `WS_EX_LAYERED` (necessário para transparência e clicar através) —
confirmado em apps WPF como o **Streamer.bot**. Fluxo:

1. Sempre tenta o jeito normal (`WindowManager`).
2. Se falhar, cria um `MirrorWindow`: janela própria com uma miniatura DWM ao vivo da original,
   onde opacidade/topo/clicar através funcionam. A original vai para fora da tela.
3. Clicar no espelho, ou ativar a original por Alt+Tab/barra de tarefas → a original volta
   ao lugar do espelho para uso normal ("ao vivo", opaca). Perdeu o foco → volta o espelho.
4. Opacidade 100% sem clicar através → espelho desligado, original devolvida ao lugar.

Pendente de confirmação pelo usuário: se o conteúdo WebView2 do Streamer.bot continua
atualizando no espelho com a original fora da tela.

## Decisões de produto

- **Tudo é reversível**: o app guarda o estado original e desfaz tudo ao sair pelo menu.
  Fechar à força deixa as janelas alteradas (limitação conhecida, documentada no README).
- **Não mexe em janelas de administrador** (UIPI bloqueia); o aviso informa a falha.
- **Uma instância só** (mutex `Local\WindowsTools.SingleInstance`).
- **Configurações** no registro do usuário: `HKCU\Software\WindowsTools` (`DragModifier`, `Language`) e
  `HKCU\...\CurrentVersion\Run\WindowsTools` (iniciar com o Windows).
- A pausa dos atalhos não é salva: o app sempre abre com os atalhos ativos.
- Distribuição: `dist\WindowsTools.exe` (arquivo único, ~200 KB, requer .NET 10 Desktop Runtime);
  opção `-SelfContained` para não exigir runtime.
