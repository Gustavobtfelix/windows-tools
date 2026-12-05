using System.Globalization;
using System.Reflection;
using WindowsTools.Localization;

namespace WindowsTools.Tests;

public class LocalizationTests
{
    public static TheoryData<string> LanguageCodes()
    {
        var data = new TheoryData<string>();
        foreach (var lang in Lang.All) data.Add(lang.Code);
        return data;
    }

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void EveryText_IsFilledIn(string code)
    {
        var texts = Lang.All.Single(l => l.Code == code).Texts;

        foreach (var prop in typeof(Texts).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            object? value = prop.GetValue(texts);
            string? text = value switch
            {
                string s => s,
                Func<int, string> f => f(3),
                Func<string, string> f => f("Ctrl+Alt+X"),
                _ => throw new InvalidOperationException($"Unsupported text type: {prop.PropertyType} ({prop.Name})"),
            };
            Assert.False(string.IsNullOrWhiteSpace(text), $"{code}: '{prop.Name}' is empty");
        }
    }

    [Theory]
    [MemberData(nameof(LanguageCodes))]
    public void ParameterizedTexts_UseTheirArgument(string code)
    {
        var t = Lang.All.Single(l => l.Code == code).Texts;

        Assert.Contains("42", t.Opacity(42));
        Assert.Contains("42", t.MenuOpacity(42));
        Assert.Contains("7", t.MenuRestoreAll(7));
        Assert.Contains("5", t.WindowsReceiveClicksAgain(5));
        Assert.Contains("Ctrl+Alt+X", t.HotkeysTakenAtStartup("Ctrl+Alt+X"));
        Assert.Contains("Ctrl+Alt+X", t.HotkeysTaken("Ctrl+Alt+X"));
        Assert.Contains("Ctrl+Alt+X", t.PressToPause("Ctrl+Alt+X"));
        Assert.Contains("Ctrl+Alt+X", t.PressToResume("Ctrl+Alt+X"));
        Assert.Contains("Win", t.HelpDragMoveShortcut("Win"));
        Assert.Contains("Win", t.HelpDragResizeShortcut("Win"));
    }

    [Fact]
    public void LanguageCodes_AreValidAndUnique()
    {
        var codes = Lang.All.Select(l => l.Code).ToList();
        Assert.Equal(codes.Count, codes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var code in codes) CultureInfo.GetCultureInfo(code); // throws if invalid
    }

    [Theory]
    [InlineData(null, "pt-BR", "pt-BR")]  // Windows in Brazilian Portuguese
    [InlineData(null, "pt-PT", "pt-BR")]  // same base language
    [InlineData(null, "en-US", "en")]
    [InlineData(null, "fr-FR", "en")]     // no translation → English
    [InlineData("en", "pt-BR", "en")]     // user's choice wins
    [InlineData("xx", "pt-BR", "pt-BR")]  // unknown choice → system
    public void Resolve_PicksTheRightLanguage(string? chosen, string system, string expected) =>
        Assert.Equal(expected, Lang.Resolve(chosen, CultureInfo.GetCultureInfo(system)).Code);
}
