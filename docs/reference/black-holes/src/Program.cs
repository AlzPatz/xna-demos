using GameTest;

namespace GravityWell;

/// <summary>
/// Launch arguments: <c>--sprite-test</c>, and <c>--capture &lt;dir&gt; --frames N</c>
/// (run N fixed steps from <see cref="Program.CaptureSeed"/>, save a PNG every 60 steps, exit).
/// </summary>
public sealed record LaunchOptions(bool SpriteTest, string? CaptureDir, int CaptureFrames)
{
    public bool Capture => CaptureDir != null;

    public static LaunchOptions Parse(string[] args)
    {
        bool spriteTest = false;
        string? dir = null;
        int? frames = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--sprite-test":
                    spriteTest = true;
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
            }
        }

        if (dir != null && frames == null) throw new ArgumentException("--capture needs --frames N.");
        if (dir == null && frames != null) throw new ArgumentException("--frames is only used with --capture <dir>.");
        return new LaunchOptions(spriteTest, dir, frames ?? 0);
    }
}

static class Program
{
    /// <summary>Fixed seed for <c>--capture</c> runs, so screenshots are reproducible.</summary>
    public const int CaptureSeed = 1;

    static void Main(string[] args)
    {
        var options = LaunchOptions.Parse(args);
        var game = new GravityWell(
            seed: options.Capture ? CaptureSeed : null,
            soundFactory: () => new MiniAudioSoundBackend(),
            // --capture feeds idle input and could never press Enter, so it starts in play.
            startInMenu: !options.Capture);
        YakHost.Run(game, options);
    }
}
