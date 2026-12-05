using System.Globalization;
using WindowsTools.Localization.Languages;

namespace WindowsTools.Localization;

/// <param name="Code">Culture name, e.g. "pt-BR" or "en".</param>
/// <param name="NativeName">Name shown in the menu, written in the language itself.</param>
internal sealed record LanguageInfo(string Code, string NativeName, Texts Texts);

/// <summary>Available languages and the one in use. Use <see cref="T"/> to read texts.</summary>
internal static class Lang
{
    /// <summary>Every available language. Add new translations here.</summary>
    public static readonly IReadOnlyList<LanguageInfo> All =
    [
        new("en", "English", English.Texts),
        new("pt-BR", "Português (Brasil)", PortugueseBrazil.Texts),
    ];

    /// <summary>Used when the Windows language has no translation.</summary>
    public static readonly LanguageInfo Fallback = All[0];

    public static LanguageInfo Current { get; private set; } = Resolve(null, CultureInfo.CurrentUICulture);

    /// <summary>Texts of the current language.</summary>
    public static Texts T => Current.Texts;

    /// <summary>Switches language. <paramref name="code"/> null = follow the Windows language.</summary>
    public static void Use(string? code) => Current = Resolve(code, CultureInfo.CurrentUICulture);

    /// <summary>
    /// Picks a language: the chosen code if it exists; otherwise the system culture
    /// (exact match, e.g. "pt-BR", then same base language, e.g. "pt-PT" → "pt-BR"); otherwise English.
    /// </summary>
    public static LanguageInfo Resolve(string? code, CultureInfo system)
    {
        if (code != null && Find(code) is { } chosen) return chosen;

        for (var c = system; !string.IsNullOrEmpty(c.Name); c = c.Parent)
        {
            if (Find(c.Name) is { } exact) return exact;
            var sameBase = All.FirstOrDefault(l =>
                CultureInfo.GetCultureInfo(l.Code).TwoLetterISOLanguageName == c.TwoLetterISOLanguageName);
            if (sameBase != null) return sameBase;
        }
        return Fallback;
    }

    private static LanguageInfo? Find(string code) =>
        All.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));
}
