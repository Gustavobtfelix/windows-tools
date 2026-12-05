# Idiomas (localização)

Todo texto que o usuário vê fica em `src/WindowsTools/Localization/`. Nunca escreva texto
visível direto no código.

```
Localization/
  Texts.cs                  contrato: uma propriedade `required` por texto
  Lang.cs                   lista de idiomas (Lang.All), idioma atual (Lang.T), escolha automática
  Languages/
    English.cs              "en" — também o idioma reserva (fallback)
    PortugueseBrazil.cs     "pt-BR"
```

## Como funciona

- `Texts` tem só propriedades `required`: um idioma sem algum texto **não compila**.
- Textos com valor variável são funções (`Func<int, string>`, `Func<string, string>`), para
  cada idioma montar a frase na ordem que precisar: `Opacity = p => $"Opacidade: {p}%"`.
- Atalhos (`Ctrl+Alt+T`) e o nome do app (`TrayApp.AppName`) não são traduzidos.
- Uso no código: `Lang.T.MenuExit`, `Lang.T.Opacity(70)`.
- Escolha do idioma (`Lang.Resolve`): escolha do usuário no menu → idioma do Windows (exato,
  depois mesmo idioma base: `pt-PT` → `pt-BR`) → inglês.
- A escolha fica em `HKCU\Software\WindowsTools\Language` (ausente = automático).
- `Program.Main` chama `Lang.Use(...)` antes de tudo; o menu "Idioma" chama de novo. O menu é
  remontado a cada abertura, então muda na hora; o OSD usa o idioma atual a cada mensagem.

## Adicionar um texto novo

1. Propriedade `required` em `Texts.cs`, no grupo certo, com `/// <summary>` em inglês
   explicando onde aparece e o que são os argumentos.
2. Preencher em **todos** os arquivos de `Languages/` (o build acusa os que faltarem).
3. Usar via `Lang.T.NomeDoTexto`.
4. Se for função, incluir no teste `ParameterizedTexts_UseTheirArgument`.

## Adicionar um idioma

1. Copiar `Languages/English.cs` para `Languages/<NomeDoIdioma>.cs` (ex.: `Spanish.cs`),
   renomear a classe e traduzir os valores.
2. Registrar em `Lang.All`: `new("es", "Español", Spanish.Texts)` — código de cultura válido
   (`es`, `es-MX`, `fr`, `de-DE`...) e o nome do idioma escrito nele mesmo.
3. `dotnet test` (os testes de `LocalizationTests` rodam para todo idioma de `Lang.All`).
4. Atualizar a lista de idiomas no `README.md`.

`MenuLanguage` deve manter a palavra "Language" (ex.: "Idioma (Language)"), para qualquer
pessoa achar o menu mesmo sem entender o idioma atual.
