using Microsoft.Win32;

namespace WindowsTools;

internal enum DragModifier { Alt, Win, Disabled }

/// <summary>Preferências salvas no registro do usuário (HKCU).</summary>
internal sealed class Settings
{
    private const string KeyPath = @"Software\WindowsTools";
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "WindowsTools";

    public DragModifier DragModifier { get; set; } = DragModifier.Alt;

    /// <summary>Language code chosen in the menu (e.g. "pt-BR"); null = follow the Windows language.</summary>
    public string? Language { get; set; }

    public static Settings Load()
    {
        var s = new Settings();
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        if (key?.GetValue(nameof(DragModifier)) is string v && Enum.TryParse(v, out DragModifier m))
            s.DragModifier = m;
        if (key?.GetValue(nameof(Language)) is string lang && lang.Length > 0)
            s.Language = lang;
        return s;
    }

    public void Save()
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue(nameof(DragModifier), DragModifier.ToString());
        if (Language != null) key.SetValue(nameof(Language), Language);
        else key.DeleteValue(nameof(Language), throwOnMissingValue: false);
    }

    /// <summary>Iniciar junto com o Windows (chave Run do usuário).</summary>
    public static bool AutoStart
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunPath);
            return key?.GetValue(RunName) is string;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunPath);
            if (value) key.SetValue(RunName, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(RunName, throwOnMissingValue: false);
        }
    }
}
