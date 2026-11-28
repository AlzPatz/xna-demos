using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Capture;

/// <summary>
/// One capture script per registered demo id, for <c>--capture &lt;dir&gt; --frames N --script</c>.
/// Frame N is the Nth fixed step after <c>--demo &lt;id&gt;</c> launched the demo (at the demo's own
/// step rate); the manager captures <c>--frames &lt;ActionFrame&gt;</c>, so the last step run is
/// frame ActionFrame - 1. Keyboard and mouse only, mouse in the demo's virtual pixels.
///
/// Rules every script keeps: an edge-triggered key or click (WasPressed) is held for at least one
/// frame and then let go for at least one frame before it is pressed again; nothing ever holds
/// Escape (leaves the demo), F11 (fullscreen) or H (the controls overlay would cover the shot).
/// Frame numbers were chosen from the demo code (title/menu flow, tick lengths, swing timing) and
/// are checked by CaptureScriptTests, which plays each script headless to its ActionFrame.
/// </summary>
public static class CaptureScripts
{
    private static readonly CaptureScript[] Scripts =
    {
        PhonoJack(),
        GrappleGranny(),
        GoodOleGolf(),
        BeatPlatformer(),
        DragSim(),
        CarHandling(),
        Shmup(),
        VerletRope(),
        Ripple(),
        DansCardGames(),
        PokaPlaya(),
        Snake(),
    };

    public static IReadOnlyList<CaptureScript> All => Scripts;

    /// <summary>The script for <paramref name="id"/>, or null if there is none.</summary>
    public static CaptureScript? For(string id)
    {
        foreach (var s in Scripts)
            if (s.DemoId == id) return s;
        return null;
    }

    /// <summary>
    /// 60 Hz. Enter on frame 0 leaves the logo (that step only switches screens); then run right
    /// with the fast acceleration, and hold jump from frame 130 (the ground jump fires on the first
    /// grounded step it is held). The level-start canvas swing takes about 98 level steps, so the
    /// shot at 142 is in play with PhonoJack rising.
    /// </summary>
    private static CaptureScript PhonoJack() => new ScriptBuilder()
        .Tap(0, Key.Enter)
        .Hold(2, 160, Key.Right, Key.LeftShift)
        .Hold(130, 150, Key.Space)
        .Build("phonojack", 142);

    /// <summary>
    /// 30 Hz. A click skips the splash (its only exit besides the 5 s timeout), Enter picks PLAY,
    /// frame 3 places Granny on level 0. Up held on frames 3-15 pulls the launch from 120 to the
    /// 200 maximum (6.7 px a step), and Space at 17 fires it at the default 45 degrees: 16 m/s,
    /// about 9.4 px right a step, apex near (340, 212) after 35 steps, landing just short of the
    /// goal box at about step 77. Level 0 has no ceiling, so the W grapple (60 degrees up) has
    /// nothing to hook in the air; the left mouse grapple aims at the cursor instead. Pressed at 68
    /// (50 steps of flight, Granny near (483, 246), coming down) on a point inside the goal box,
    /// the rope hooks the box's edge (the first grey or green pixel on the line) and is held on.
    /// The shot at 74 is six rope steps later: Granny swinging in toward the green zone, still
    /// some 200 px above the red floor.
    /// </summary>
    private static CaptureScript GrappleGranny() => new ScriptBuilder()
        .Click(0, new Vector2(400, 240))
        .Tap(2, Key.Enter)
        .Hold(3, 16, Key.Up)
        .Tap(17, Key.Space)
        .Drag(68, 90, new Vector2(768, 460), new Vector2(768, 460))
        .Build("grapple-granny", 74);

    /// <summary>
    /// 60 Hz. A click skips the splash, Enter starts the game, frame 3 starts the hole, Space tees
    /// off, then Space held for 40 frames (about 0.63 power at the 45 degree default aim) and let go
    /// at 46. The swing then takes about 40 steps (flick, two 300 ms halves) before the ball flies,
    /// so the shot at 130 has the ball in the air and the golfer following through.
    /// </summary>
    private static CaptureScript GoodOleGolf() => new ScriptBuilder()
        .Click(0, new Vector2(400, 240))
        .Tap(2, Key.Enter)
        .Tap(4, Key.Space)
        .Hold(6, 46, Key.Space)
        .Build("good-ole-golf", 130);

    /// <summary>60 Hz, no title. Walk right the whole way; jump held from frame 90, shot mid-jump.</summary>
    private static CaptureScript BeatPlatformer() => new ScriptBuilder()
        .Hold(0, 120, Key.Right)
        .Hold(90, 100, Key.Space)
        .Build("beat-platformer", 98);

    /// <summary>60 Hz, no title. Full throttle, one gear up (E) at frame 120, throttle still held.</summary>
    private static CaptureScript DragSim() => new ScriptBuilder()
        .Hold(0, 180, Key.W)
        .Tap(120, Key.E)
        .Build("drag-sim", 180);

    /// <summary>60 Hz, no title. Throttle the whole way, steering left from frame 60 to 120.</summary>
    private static CaptureScript CarHandling() => new ScriptBuilder()
        .Hold(0, 180, Key.Up)
        .Hold(60, 120, Key.Left)
        .Build("car-handling", 180);

    /// <summary>60 Hz, no title, no shooting in the port. Fly up for 60 frames, then down for 20.</summary>
    private static CaptureScript Shmup() => new ScriptBuilder()
        .Hold(0, 60, Key.Up)
        .Hold(70, 90, Key.Down)
        .Build("shmup", 90);

    /// <summary>30 Hz, 480x800. Grab the ball and drag it across the canvas, still held at the shot.</summary>
    private static CaptureScript VerletRope() => new ScriptBuilder()
        .Drag(5, 60, new Vector2(100, 250), new Vector2(400, 600))
        .Build("verlet-rope", 60);

    /// <summary>30 Hz, 800x480. Four separate clicks at different points, then a drag.</summary>
    private static CaptureScript Ripple() => new ScriptBuilder()
        .Click(5, new Vector2(200, 150))
        .Click(12, new Vector2(600, 120))
        .Click(19, new Vector2(400, 300))
        .Click(26, new Vector2(150, 380))
        .Drag(33, 50, new Vector2(500, 350), new Vector2(700, 250))
        .Build("ripple", 56);

    /// <summary>
    /// 60 Hz, 800x480. "Deal" three cards off the stack at (0,0): press near (10,10), drag out, let
    /// go; the third is still held at the shot.
    /// </summary>
    private static CaptureScript DansCardGames() => new ScriptBuilder()
        .Drag(5, 35, new Vector2(10, 10), new Vector2(250, 200))
        .Drag(40, 70, new Vector2(10, 10), new Vector2(350, 200))
        .Drag(75, 100, new Vector2(10, 10), new Vector2(450, 200))
        .Build("dans-card-games", 100);

    /// <summary>60 Hz. Type 5, 0 (bet 50), Right (+10 = 60), Enter deals to the flop.</summary>
    private static CaptureScript PokaPlaya() => new ScriptBuilder()
        .Tap(5, Key.D5)
        .Tap(8, Key.D0)
        .Tap(11, Key.Right)
        .Tap(14, Key.Enter)
        .Build("pokaplaya", 30);

    /// <summary>
    /// 60 Hz. The snake ticks every 24 steps (frames 23, 47, 71, 95, 119, 143). Left at 30 turns it
    /// up on the tick at 47, Left at 100 turns it left on the tick at 119: a U-turn three rows above
    /// its own body, so it cannot crash. The seeded apple is not chased.
    /// </summary>
    private static CaptureScript Snake() => new ScriptBuilder()
        .Tap(30, Key.Left)
        .Tap(100, Key.Left)
        .Build("snake", 150);
}
