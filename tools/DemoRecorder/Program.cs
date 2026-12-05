using WindowsTools.Localization;

namespace DemoRecorder;

/// <summary>
/// Usage: DemoRecorder &lt;framesDir&gt; [demo names...]
/// Writes PNG frames to framesDir\&lt;demo&gt;\; tools\record-demos.ps1 turns them into GIFs.
/// Exit codes: 0 ok, 1 error, 3 a foreign window was over the recording area.
/// </summary>
internal static class Program
{
    private static readonly Size AreaSize = new(960, 600);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: DemoRecorder <framesDir> [demo names...]");
            return 1;
        }
        string framesDir = args[0];
        string[] names = args.Length > 1 ? args[1..] : Demos.Names;

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Lang.Use("pt-BR"); // the README is in Portuguese

        var work = Screen.PrimaryScreen!.WorkingArea;
        var area = new Rectangle(work.X + (work.Width - AreaSize.Width) / 2, work.Y + (work.Height - AreaSize.Height) / 2,
            AreaSize.Width, AreaSize.Height);

        int exitCode = 0;
        var stage = new Stage(area);
        stage.Shown += async (_, _) =>
        {
            using var rec = new Recorder(stage);
            var demos = new Demos(rec, stage);
            try
            {
                await Task.Delay(500);
                foreach (var name in names)
                {
                    Console.WriteLine($"Recording {name}...");
                    rec.Begin(Path.Combine(framesDir, name));
                    rec.EnsureNothingForeignOnTop();
                    try { await demos.Run(name); }
                    finally { demos.Cleanup(); }
                    await Task.Delay(400);
                }
                Console.WriteLine("Done.");
            }
            catch (ForeignWindowException ex)
            {
                Console.Error.WriteLine(ex.Message);
                exitCode = 3;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                exitCode = 1;
            }
            finally
            {
                stage.Close();
            }
        };
        Application.Run(stage);
        return exitCode;
    }
}
