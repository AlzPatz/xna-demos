using XnaDemos.Capture;
using XnaDemos.Framework;
using XnaDemos.Host;

namespace XnaDemos;

/// <summary>
/// Launch arguments: <c>--demo &lt;id&gt;</c> (start in that demo), <c>--capture &lt;dir&gt; --frames N</c>
/// (run N fixed steps, save PNG frames, exit), <c>--script</c> (only with --capture: the running
/// demo gets its scripted input from Capture/ instead of none) and <c>--list</c> (print ids, titles
/// and each demo's script ActionFrame, no window).
/// </summary>
public sealed record LaunchOptions(string? DemoId, string? CaptureDir, int CaptureFrames, bool List, bool Script)
{
    public bool Capture => CaptureDir != null;

    public static LaunchOptions Parse(string[] args)
    {
        string? demo = null;
        string? dir = null;
        int? frames = null;
        bool list = false;
        bool script = false;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--demo":
                    if (i + 1 >= args.Length) throw new ArgumentException("--demo needs a demo id (see --list).");
                    demo = args[++i];
                    break;
                case "--capture":
                    if (i + 1 >= args.Length) throw new ArgumentException("--capture needs a directory.");
                    dir = args[++i];
                    break;
                case "--frames":
                    if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out int n) || n <= 0)
                        throw new ArgumentException("--frames needs a positive whole number.");
                    frames = n;
                    i++;
                    break;
                case "--list":
                    list = true;
                    break;
                case "--script":
                    script = true;
                    break;
            }
        }

        // --script is checked first so that "--frames N --script" without --capture names --script;
        // argument lists without --script reach the two older checks exactly as before.
        if (dir == null && script) throw new ArgumentException("--script is only used with --capture <dir>.");
        if (dir != null && frames == null) throw new ArgumentException("--capture needs --frames N.");
        if (dir == null && frames != null) throw new ArgumentException("--frames is only used with --capture <dir>.");
        return new LaunchOptions(demo, dir, frames ?? 0, list, script);
    }
}

public static class Program
{
    /// <summary>Fixed seed for <c>--capture</c> runs, so screenshots are reproducible.</summary>
    public const int CaptureSeed = 1;

    public static int Main(string[] args)
    {
        LaunchOptions options;
        try
        {
            options = LaunchOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }

        var demos = DemoRegistry.Discover(typeof(Program).Assembly);

        if (options.List)
        {
            // Third column: the frame for the demo's action shot (--capture <dir> --frames <it> --script).
            foreach (var d in demos)
                Console.WriteLine($"{d.Attribute.Id}\t{d.Attribute.Title}\t{CaptureScripts.For(d.Attribute.Id)?.ActionFrame}");
            return 0;
        }

        if (options.DemoId != null && !demos.Any(d => d.Id == options.DemoId))
        {
            Console.Error.WriteLine($"Unknown demo id '{options.DemoId}'. Run with --list to see the ids.");
            return 1;
        }

        var baseDir = AppContext.BaseDirectory;
        var sound = SoundManager.Create(() => new MiniAudioSoundBackend(), baseDir);
        var textures = new AssetTextures(baseDir);
        var images = new StbImages(baseDir);
        var seeds = new Random(options.Capture ? CaptureSeed : Environment.TickCount);

        var shell = new LauncherShell(demos,
            (info, size) => new DemoContext(textures, images, sound, new Random(seeds.Next()), size),
            sound);
        if (options.DemoId != null) shell.TryLaunch(options.DemoId);

        YakHost.Run(shell, sound, baseDir, options);
        return 0;
    }
}
