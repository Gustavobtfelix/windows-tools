using WindowsTools.Tests.Helpers;
using static WindowsTools.Native;

namespace WindowsTools.Tests;

/// <summary>Modo espelho, testado numa janela WPF (que recusa transparência, como o Streamer.bot).</summary>
[Trait("Category", "Desktop")]
public class MirrorTests
{
    [Fact]
    public void Espelho_TiraAOriginalDaTelaEDevolveNoMesmoLugar()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.Wpf);
        var before = target.Rect;

        Sta.Run(() =>
        {
            var mirrors = new MirrorManager();
            var mirror = mirrors.Create(target.Handle, 50, clickThrough: false);
            Assert.NotNull(mirror);
            Sta.Pump(200);

            Assert.False(SystemInformation.VirtualScreen.IntersectsWith(target.Rect)); // original fora da tela
            Assert.Equal(VisibleBounds(target.Handle).Size, mirror.Bounds.Size);
            Assert.Equal(50, mirror.OpacityPercent);
            Assert.Equal(target.Handle, mirrors.Resolve(mirror.Handle));
            Assert.True(WindowManager.IsManageable(mirror.Handle));

            mirrors.Remove(target.Handle);
        });

        Assert.Equal(before, target.Rect);
    }

    [Fact]
    public void Espelho_ClicarAtravesDeixaOCliquePassar()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.Wpf);

        Sta.Run(() =>
        {
            var mirrors = new MirrorManager();
            var mirror = mirrors.Create(target.Handle, 60, clickThrough: false)!;
            mirror.SetTopmost(true);
            Sta.Pump(200);
            var center = new POINT { X = mirror.Bounds.Left + mirror.Width / 2, Y = mirror.Bounds.Top + mirror.Height / 2 };

            Assert.Equal(mirror.Handle, WindowManager.RootWindowAt(center));
            mirror.SetClickThrough(true);
            Assert.NotEqual(mirror.Handle, WindowManager.RootWindowAt(center));

            mirrors.RemoveAll();
        });
    }

    [Fact]
    public void Espelho_AoVivoEDeVoltaMantemPosicao()
    {
        using var target = TargetWindow.Open(TargetWindow.Kind.Wpf);
        var before = target.Rect;

        Sta.Run(() =>
        {
            var mirrors = new MirrorManager();
            var mirror = mirrors.Create(target.Handle, 50, clickThrough: false)!;
            Sta.Pump(150);

            mirror.ShowLive(activate: false); // o que acontece ao clicar no espelho
            Assert.True(mirror.IsLive);
            Assert.False(mirror.Visible);
            Assert.Equal(before, target.Rect);

            mirror.ShowMirror(); // o que acontece ao clicar fora
            Assert.False(mirror.IsLive);
            Assert.True(mirror.Visible);
            Assert.False(SystemInformation.VirtualScreen.IntersectsWith(target.Rect));

            mirrors.Remove(target.Handle);
        });

        Assert.Equal(before, target.Rect);
    }

    [Fact]
    public void Espelho_SomeQuandoAOriginalFecha()
    {
        var target = TargetWindow.Open(TargetWindow.Kind.Wpf);

        Sta.Run(() =>
        {
            var mirrors = new MirrorManager();
            Assert.NotNull(mirrors.Create(target.Handle, 50, clickThrough: false));
            target.Dispose();
            Sta.Pump(500); // o timer do espelho percebe que a original sumiu
            Assert.Equal(0, mirrors.Count);
        });
    }

    private static Rectangle VisibleBounds(IntPtr h) => GetVisibleBounds(h).ToRectangle();
}
