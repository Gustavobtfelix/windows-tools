using WindowsTools;
using WindowsTools.Localization;
using static WindowsTools.Native;

namespace DemoRecorder;

/// <summary>
/// The demo scenes. Each one runs the app's real code (WindowManager, MirrorManager, Osd) on
/// TestTarget windows. The cursor and key badges are drawn on the frames to show what the user
/// would do; shortcuts are not actually pressed (no input injection).
/// </summary>
internal sealed class Demos(Recorder rec, Stage stage)
{
    private const string Chat = "ana: alguém joga hoje?|bruno: bora, 21h!|carla: eu entro também|ana: fechou!";
    private const string Notes = "Lista de tarefas||• revisar o PR|• gravar os GIFs|• atualizar a documentação";

    private readonly WindowManager _wm = new();
    private readonly Osd _osd = new();

    public static readonly string[] Names = ["sempre-no-topo", "transparencia", "clicar-atraves", "arrastar", "modo-espelho"];

    public Task Run(string name) => name switch
    {
        "sempre-no-topo" => Topmost(),
        "transparencia" => Transparency(),
        "clicar-atraves" => ClickThrough(),
        "arrastar" => Drag(),
        "modo-espelho" => Mirror(),
        _ => throw new ArgumentException($"Unknown demo: {name}"),
    };

    public void Cleanup()
    {
        _wm.RestoreAll();
        _osd.Hide();
        rec.CloseTargets();
    }

    private async Task Topmost()
    {
        var t = Lang.T;
        var notes = rec.Open("Notas", Notes, new Rectangle(110, 80, 400, 270));
        var browser = rec.Open("Documentação", "SetWindowPos||HWND_TOPMOST coloca a janela|acima de todas as que não são topmost.",
            new Rectangle(360, 200, 480, 300), dark: false);
        rec.Overlay.Cursor = new Point(760, 540);
        await rec.Hold(700);

        // "Click" the notes window, then pin it.
        await rec.MoveCursor(new Point(220, 120), 700);
        await Click(() => Recorder.BringToTop(notes));
        await rec.Press(["Ctrl", "Alt", "T"], () =>
        {
            _wm.SetTopmost(notes, true);
            _osd.ShowMessage(t.TopmostOn, notes);
        }, 1000);

        // Clicking the other window no longer covers the pinned one.
        await rec.MoveCursor(new Point(700, 450), 800);
        await Click(() => Recorder.BringToTop(browser));
        await rec.Hold(1800);
    }

    private async Task Transparency()
    {
        var t = Lang.T;
        var chat = rec.Open("Chat", Chat, new Rectangle(170, 110, 420, 300), dark: false);
        rec.Overlay.Cursor = new Point(760, 520);
        await rec.Hold(700);

        foreach (int p in new[] { 90, 80, 70, 60 })
            await rec.Press(["Ctrl", "Alt", "↓"], () => SetOpacity(chat, p), 300);
        await rec.Hold(500);

        // Mouse wheel over the window.
        await rec.MoveCursor(new Point(470, 300), 700);
        rec.Overlay.Keys = ["Ctrl", "Alt", "roda do mouse"];
        await rec.Hold(300);
        foreach (int p in new[] { 55, 50, 45, 40 })
        {
            SetOpacity(chat, p);
            await rec.Hold(280);
        }
        await rec.Hold(600);
        rec.Overlay.Keys = [];
        await rec.Hold(500);

        await rec.Press(["Ctrl", "Alt", "0"], () => SetOpacity(chat, 100), 1200);
    }

    private async Task ClickThrough()
    {
        var t = Lang.T;
        var chat = rec.Open("Chat", Chat, new Rectangle(300, 150, 400, 290), dark: false);
        _wm.SetTopmost(chat, true);
        _wm.SetOpacity(chat, 70);
        rec.Overlay.Cursor = new Point(760, 520);
        await rec.Hold(700);

        await rec.Press(["Ctrl", "Alt", "C"], () =>
        {
            _wm.SetClickThrough(chat, true);
            _osd.ShowMessage(t.ClickThroughOn, chat, subtitle: t.ClickThroughDisableAllHint);
        }, 900);

        // The click goes to the editor behind the chat. The highlight is driven by the real
        // hit test: it only happens if the point really belongs to the stage.
        var target = new Point(370, stage.TextTop + 12 * stage.LineHeight + 10);
        await rec.MoveCursor(target, 900);
        await Click(() =>
        {
            var screen = new POINT { X = rec.Area.X + target.X, Y = rec.Area.Y + target.Y };
            if (WindowManager.RootWindowAt(screen) == stage.Handle) stage.Highlight(stage.LineAt(target));
        });
        await rec.Hold(1300);

        await rec.Press(["Ctrl", "Alt", "Shift", "C"], () =>
        {
            int n = _wm.DisableAllClickThrough();
            _osd.ShowMessage(t.ClickThroughOff, chat, subtitle: t.WindowsReceiveClicksAgain(n));
        }, 1300);
    }

    private async Task Drag()
    {
        var notes = rec.Open("Notas", Notes, new Rectangle(120, 110, 380, 260));
        GetWindowRect(notes, out var start);
        rec.Overlay.Cursor = new Point(620, 500);
        await rec.Hold(600);

        // Alt + left drag anywhere in the window: move.
        var grab = new Point(300, 260);
        await rec.MoveCursor(grab, 700);
        rec.Overlay.Keys = ["Alt"];
        await rec.Hold(300);
        rec.Overlay.MouseDown = true;
        var drop = new Point(540, 320);
        await rec.MoveCursor(drop, 1100, _ =>
        {
            var c = rec.Overlay.Cursor!.Value;
            SetWindowPos(notes, IntPtr.Zero, start.Left + c.X - grab.X, start.Top + c.Y - grab.Y, 0, 0,
                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        });
        rec.Overlay.MouseDown = false;
        rec.Overlay.Keys = [];
        await rec.Hold(500);

        // Alt + right drag near a corner: resize from that corner.
        GetWindowRect(notes, out var moved);
        var corner = new Point(moved.Right - rec.Area.X - 40, moved.Bottom - rec.Area.Y - 40);
        await rec.MoveCursor(corner, 600);
        rec.Overlay.Keys = ["Alt"];
        await rec.Hold(300);
        rec.Overlay.RightButton = true;
        rec.Overlay.MouseDown = true;
        var end = new Point(corner.X + 130, corner.Y + 90);
        await rec.MoveCursor(end, 1100, _ =>
        {
            var c = rec.Overlay.Cursor!.Value;
            SetWindowPos(notes, IntPtr.Zero, 0, 0, moved.Width + c.X - corner.X, moved.Height + c.Y - corner.Y,
                SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
        });
        rec.Overlay.MouseDown = false;
        rec.Overlay.RightButton = false;
        rec.Overlay.Keys = [];
        await rec.Hold(1300);
    }

    private async Task Mirror()
    {
        var t = Lang.T;
        // WPF window: refuses transparency, like Streamer.bot.
        var chat = rec.Open("Chat (app WPF)", Chat, new Rectangle(170, 110, 420, 300), wpf: true, dark: false);
        var mirrors = new MirrorManager();
        rec.Overlay.Cursor = new Point(760, 520);
        await rec.Hold(700);

        try
        {
            foreach (int p in new[] { 90, 80, 70, 60 })
            {
                await rec.Press(["Ctrl", "Alt", "↓"], () =>
                {
                    // Same order as TrayApp.SetOpacity: normal way first, mirror when it fails.
                    var mirror = mirrors.Get(chat);
                    if (mirror == null && !_wm.SetOpacity(chat, p))
                        mirror = mirrors.Create(chat, p, clickThrough: false);
                    mirror?.SetOpacity(p);
                    _osd.ShowMessage(t.Opacity(p), mirror?.Handle ?? chat, p, mirror != null ? t.MirrorHint : null);
                }, 350);
            }
            await rec.Hold(1800);
        }
        finally
        {
            mirrors.RemoveAll();
        }
    }

    private void SetOpacity(IntPtr h, int percent)
    {
        _wm.SetOpacity(h, percent);
        _osd.ShowMessage(Lang.T.Opacity(percent), h, percent);
    }

    private async Task Click(Action action)
    {
        rec.Overlay.MouseDown = true;
        await rec.Hold(150);
        action();
        await rec.Hold(200);
        rec.Overlay.MouseDown = false;
        await rec.Hold(300);
    }
}
