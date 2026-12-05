using WindowsTools.Tests.Helpers;
using static WindowsTools.Native;

namespace WindowsTools.Tests;

/// <summary>Testes de integração: abrem janelas reais (TestTarget) e conferem o efeito no Windows.</summary>
[Trait("Category", "Desktop")]
public class WindowManagerTests
{
    [Fact]
    public void Opacidade_AplicaEDepoisRemoveOLayered()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.WinForms);
        var wm = new WindowManager();

        Assert.True(wm.SetOpacity(target.Handle, 50));
        Assert.Equal(50, WindowManager.GetOpacity(target.Handle));
        Assert.NotEqual(0, GetExStyle(target.Handle) & WS_EX_LAYERED);

        Assert.True(wm.SetOpacity(target.Handle, 100));
        Assert.Equal(100, WindowManager.GetOpacity(target.Handle));
        Assert.Equal(0, GetExStyle(target.Handle) & WS_EX_LAYERED); // devolve o estilo original
    }

    [Fact]
    public void SempreNoTopo_LigaEDesliga()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.WinForms);
        var wm = new WindowManager();

        Assert.True(wm.SetTopmost(target.Handle, true));
        Assert.True(WindowManager.IsTopmost(target.Handle));
        Assert.True(wm.SetTopmost(target.Handle, false));
        Assert.False(WindowManager.IsTopmost(target.Handle));
    }

    [Fact]
    public void ClicarAtraves_CliquePassaPelaJanela()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.WinForms);
        var wm = new WindowManager();
        wm.SetTopmost(target.Handle, true); // garante que nada está por cima do ponto testado
        var center = Center(target.Rect);

        Assert.Equal(target.Handle, WindowManager.RootWindowAt(center));
        Assert.True(wm.SetClickThrough(target.Handle, true));
        Assert.True(WindowManager.IsClickThrough(target.Handle));
        Assert.NotEqual(target.Handle, WindowManager.RootWindowAt(center));

        Assert.True(wm.SetClickThrough(target.Handle, false));
        Assert.Equal(target.Handle, WindowManager.RootWindowAt(center));
        wm.RestoreAll();
    }

    [Fact]
    public void Opacidade100_NaoDesligaClicarAtraves()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.WinForms);
        var wm = new WindowManager();

        wm.SetOpacity(target.Handle, 40);
        wm.SetClickThrough(target.Handle, true);
        wm.SetOpacity(target.Handle, 100);

        Assert.True(WindowManager.IsClickThrough(target.Handle));
        Assert.Equal(100, WindowManager.GetOpacity(target.Handle));
    }

    [Fact]
    public void RestoreAll_DesfazTudo()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.WinForms);
        int originalStyle = GetExStyle(target.Handle);
        var wm = new WindowManager();

        wm.SetTopmost(target.Handle, true);
        wm.SetOpacity(target.Handle, 30);
        wm.SetClickThrough(target.Handle, true);
        Assert.Equal(1, wm.ModifiedCount());

        wm.RestoreAll();

        Assert.Equal(originalStyle, GetExStyle(target.Handle));
        Assert.Equal(0, wm.ModifiedCount());
    }

    [Fact]
    public void JanelaWpf_RecusaTransparencia()
    {
        // Documenta por que o modo espelho existe: apps WPF desfazem o WS_EX_LAYERED.
        using var target = TargetWindow.Open(TargetWindow.Kind.Wpf);
        var wm = new WindowManager();

        Assert.False(wm.SetOpacity(target.Handle, 50));
        Assert.False(wm.SetClickThrough(target.Handle, true));
        Assert.Equal(0, GetExStyle(target.Handle) & WS_EX_LAYERED);
    }

    [Fact]
    public void IsManageable_RecusaBarraDeTarefas()
    {
        IntPtr taskbar = FindWindowByClass("Shell_TrayWnd");
        if (taskbar != IntPtr.Zero) Assert.False(WindowManager.IsManageable(taskbar));
        Assert.False(WindowManager.IsManageable(IntPtr.Zero));
    }

    private static POINT Center(Rectangle r) => new() { X = r.Left + r.Width / 2, Y = r.Top + r.Height / 2 };

    private static IntPtr FindWindowByClass(string cls)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, _) =>
        {
            if (GetClassName(h) == cls) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }
}
