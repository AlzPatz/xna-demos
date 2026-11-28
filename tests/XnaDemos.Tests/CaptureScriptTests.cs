using System.Drawing;
using System.Numerics;
using XnaDemos.Capture;
using XnaDemos.Framework;
using BeatPlatformerDemo = global::XnaDemos.Demos.BeatPlatformer.BeatPlatformerDemo;
using CarHandlingDemo = global::XnaDemos.Demos.CarHandling.CarHandlingDemo;
using DansCardGamesDemo = global::XnaDemos.Demos.Dan.DansCardGames.DansCardGamesDemo;
using DragSimDemo = global::XnaDemos.Demos.DragSim.DragSimDemo;
using GolfGameState = global::XnaDemos.Demos.GoodOleGolf.GolfGameState;
using GolfProgramState = global::XnaDemos.Demos.GoodOleGolf.GolfProgramState;
using GoodOleGolfDemo = global::XnaDemos.Demos.GoodOleGolf.GoodOleGolfDemo;
using GrannyBody = global::XnaDemos.Demos.GrappleGranny.Granny;
using GrannyFlightState = global::XnaDemos.Demos.GrappleGranny.GrannyState;
using GrannyGameState = global::XnaDemos.Demos.GrappleGranny.GameState;
using GrannyLevelMask = global::XnaDemos.Demos.GrappleGranny.LevelMask;
using GrannyProgramState = global::XnaDemos.Demos.GrappleGranny.ProgramState;
using GrappleGrannyDemo = global::XnaDemos.Demos.GrappleGranny.GrappleGrannyDemo;
using PhonoJackDemo = global::XnaDemos.Demos.PhonoJack.PhonoJackDemo;
using PhonoJackPlayerState = global::XnaDemos.Demos.PhonoJack.PhonoJackPlayerState;
using PhonoJackScreen = global::XnaDemos.Demos.PhonoJack.PhonoJackScreen;
using PokaPlayaDemo = global::XnaDemos.Demos.Dan.PokaPlaya.PokaPlayaDemo;
using RippleDemo = global::XnaDemos.Demos.Toys.Ripple.RippleDemo;
using ShmupDemo = global::XnaDemos.Demos.Shmup.ShmupDemo;
using SnakeDemo = global::XnaDemos.Demos.Dan.Snake.SnakeDemo;
using VerletRopeDemo = global::XnaDemos.Demos.Toys.VerletRope.VerletRopeDemo;

namespace XnaDemos.Tests;

/// <summary>
/// The --capture --script input: every registered demo has a script, the scripted source replays
/// it frame by frame, and each script played headless through the launcher (seeded as Program
/// seeds a capture run) reaches gameplay and changes something visible by its ActionFrame.
/// </summary>
public class CaptureScriptTests
{
    /// <summary>The capture window (YakHost.WindowWidth/Height).</summary>
    private const int WindowW = 1280, WindowH = 720;

    private static IReadOnlyList<DemoInfo> Registered() => DemoRegistry.Discover(typeof(LauncherShell).Assembly);

    public static TheoryData<string> RegisteredIds()
    {
        var data = new TheoryData<string>();
        foreach (var d in Registered()) data.Add(d.Id);
        return data;
    }

    // ---------------------------------------------------------------- (a) coverage

    [Fact]
    public void EveryRegisteredDemoHasAScriptWithAPositiveActionFrame()
    {
        var registered = Registered().Select(d => d.Id).ToArray();
        Assert.Equal(12, registered.Length);
        var missing = registered.Where(id => CaptureScripts.For(id) == null).ToArray();
        Assert.True(missing.Length == 0, "No capture script for: " + string.Join(", ", missing));
        foreach (var id in registered)
        {
            var s = CaptureScripts.For(id)!;
            Assert.Equal(id, s.DemoId);
            Assert.True(s.ActionFrame > 0, $"{id}: ActionFrame {s.ActionFrame}");
        }
    }

    [Fact]
    public void EveryScriptNamesARegisteredDemoOnce()
    {
        var registered = Registered().Select(d => d.Id).ToHashSet();
        var ids = CaptureScripts.All.Select(s => s.DemoId).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        var unknown = ids.Where(id => !registered.Contains(id)).ToArray();
        Assert.True(unknown.Length == 0, "Scripts for unregistered ids: " + string.Join(", ", unknown));
    }

    [Fact]
    public void NoScriptHoldsEscapeF11OrTheControlsKey()
    {
        foreach (var s in CaptureScripts.All)
            foreach (var span in s.Spans)
            {
                Assert.DoesNotContain(Key.Escape, span.Keys);
                Assert.DoesNotContain(Key.F11, span.Keys);
                Assert.DoesNotContain(LauncherShell.ControlsKey, span.Keys);
            }
    }

    [Fact]
    public void UnknownIdHasNoScript() => Assert.Null(CaptureScripts.For("no-such-demo"));

    // ---------------------------------------------------------------- (b) the scripted source

    [Fact]
    public void ScriptAtGivesHeldKeysButtonsAndTheLatestMouse()
    {
        var script = new CaptureScript("t", 10, new[]
        {
            new ScriptSpan(2, 4, new[] { Key.Enter }, Array.Empty<MouseButton>(), null),
            new ScriptSpan(3, 6, new[] { Key.Right }, new[] { MouseButton.Left }, new Vector2(100, 50)),
            new ScriptSpan(7, 8, Array.Empty<Key>(), Array.Empty<MouseButton>(), new Vector2(300, 200)),
        });

        var f1 = script.At(1);
        Assert.Empty(f1.Keys);
        Assert.Empty(f1.Buttons);
        Assert.Equal(Vector2.Zero, f1.Mouse);

        Assert.Equal(new[] { Key.Enter }, script.At(2).Keys.ToArray());
        var f3 = script.At(3);
        Assert.Equal(new[] { Key.Right, Key.Enter }, f3.Keys.OrderBy(k => k).ToArray()); // enum order
        Assert.Equal(new[] { MouseButton.Left }, f3.Buttons.ToArray());
        Assert.Equal(new Vector2(100, 50), f3.Mouse);

        // [From, To): frame 4 drops Enter, frame 6 drops Right and the button; the mouse stays put.
        Assert.Equal(new[] { Key.Right }, script.At(4).Keys.ToArray());
        var f6 = script.At(6);
        Assert.Empty(f6.Keys);
        Assert.Empty(f6.Buttons);
        Assert.Equal(new Vector2(100, 50), f6.Mouse);
        Assert.Equal(new Vector2(300, 200), script.At(7).Mouse);
        Assert.Equal(new Vector2(300, 200), script.At(9).Mouse);
    }

    [Fact]
    public void ScriptedSourceReplaysKeysAndMouseWithNoPad()
    {
        var script = new CaptureScript("t", 10, new[]
        {
            new ScriptSpan(0, 2, new[] { Key.W }, Array.Empty<MouseButton>(), new Vector2(10, 20)),
            new ScriptSpan(1, 3, Array.Empty<Key>(), new[] { MouseButton.Right }, new Vector2(400, 240)),
        });
        var src = new ScriptedInputSource();
        var size = new Size(800, 480);

        // 1:1 letterbox: window pixels are virtual pixels.
        src.Prepare(script, 0, 800, 480, size);
        Assert.True(src.IsKeyDown(Key.W));
        Assert.False(src.IsKeyDown(Key.S));
        Assert.False(src.IsMouseButtonDown(MouseButton.Right));
        Assert.Equal(new Vector2(10, 20), src.MousePosition);

        src.Prepare(script, 1, 800, 480, size);
        Assert.True(src.IsKeyDown(Key.W));
        Assert.True(src.IsMouseButtonDown(MouseButton.Right));
        Assert.False(src.IsMouseButtonDown(MouseButton.Left));
        Assert.Equal(new Vector2(400, 240), src.MousePosition);

        src.Prepare(script, 3, 800, 480, size);
        Assert.False(src.IsKeyDown(Key.W));
        Assert.False(src.IsMouseButtonDown(MouseButton.Right));

        // No script: nothing held, mouse at the virtual origin.
        src.Prepare(null, 1, 800, 480, size);
        Assert.False(src.IsKeyDown(Key.W));
        Assert.False(src.IsMouseButtonDown(MouseButton.Right));
        Assert.Equal(Vector2.Zero, src.MousePosition);

        foreach (var b in Enum.GetValues<PadButton>()) Assert.False(src.IsPadButtonDown(b));
        Assert.Equal(Vector2.Zero, src.LeftStick);
        Assert.Equal(Vector2.Zero, src.RightStick);
        Assert.Equal(0f, src.LeftTrigger);
        Assert.Equal(0f, src.RightTrigger);
        Assert.Equal(0f, src.MouseWheelTotal);
    }

    [Theory]
    [InlineData(800, 480)]   // 1.5x into 1200x720 at x 40
    [InlineData(480, 800)]   // 0.9x into 432x720 at x 424
    [InlineData(600, 600)]   // 1.2x into 720x720 at x 280
    [InlineData(1280, 720)]  // 1:1
    public void MouseMappingIsTheInverseOfTheLetterbox(int vw, int vh)
    {
        var size = new Size(vw, vh);
        var box = Letterbox.Compute(WindowW, WindowH, vw, vh);
        foreach (var v in new[] { Vector2.Zero, new Vector2(10, 10), new Vector2(vw / 2f, vh / 3f), new Vector2(vw - 1, vh - 1) })
        {
            var window = ScriptedInputSource.VirtualToWindow(v, WindowW, WindowH, size);
            var back = Letterbox.WindowToVirtual(window, box, size);
            Assert.Equal(v.X, back.X, 0.01f);
            Assert.Equal(v.Y, back.Y, 0.01f);
        }
        // The virtual origin is the letterbox rectangle's corner.
        Assert.Equal(new Vector2(box.X, box.Y), ScriptedInputSource.VirtualToWindow(Vector2.Zero, WindowW, WindowH, size));
    }

    // ---------------------------------------------------------------- (c) each script, headless

    /// <summary>A launcher seeded like Program's --capture run, with the demo launched as --demo does.</summary>
    private static LauncherShell Launch(string id)
    {
        var seeds = new Random(XnaDemos.Program.CaptureSeed);
        var textures = new AssetTextures(AppContext.BaseDirectory);
        var images = new StbImages(AppContext.BaseDirectory);
        var sound = new FakeSound();
        var shell = new LauncherShell(Registered(),
            (info, size) => new DemoContext(textures, images, sound, new Random(seeds.Next()), size), sound);
        Assert.True(shell.TryLaunch(id), id);
        return shell;
    }

    /// <summary>
    /// Runs frames 0 .. ActionFrame - 1 as YakHost.UpdateCapture does with --script (one fixed step
    /// per frame, the script prepared for that frame); <paramref name="scripted"/> false feeds no
    /// input instead (the same frames as plain --capture). <paramref name="atLaunch"/> sees the demo
    /// before frame 0, <paramref name="afterStep"/> after each step.
    /// </summary>
    private static LauncherShell Play(string id, bool scripted = true, Action<int, IDemo>? afterStep = null,
                                      Action<IDemo>? atLaunch = null)
    {
        var script = CaptureScripts.For(id);
        Assert.NotNull(script);
        var shell = Launch(id);
        atLaunch?.Invoke(shell.CurrentDemo!);
        var source = new ScriptedInputSource();
        for (int frame = 0; frame < script!.ActionFrame; frame++)
        {
            source.Prepare(scripted ? script : null, frame, WindowW, WindowH, shell.CurrentVirtualSize);
            int ran = shell.Tick(shell.CurrentFixedStepSeconds, source, WindowW, WindowH);
            Assert.Equal(1, ran);
            Assert.True(shell.State == ShellState.Running && shell.CurrentInfo?.Id == id,
                $"{id}: left the demo at frame {frame}");
            afterStep?.Invoke(frame, shell.CurrentDemo!);
        }
        return shell;
    }

    [Theory]
    [MemberData(nameof(RegisteredIds))]
    public void ScriptReachesVisibleGameplayByItsActionFrame(string id)
    {
        switch (id)
        {
            case "phonojack": PhonoJackRunsAndJumps(); break;
            case "grapple-granny": GrappleGrannyLaunchesAndMoves(); break;
            case "good-ole-golf": GoodOleGolfSwings(); break;
            case "shmup": ShmupFlies(); break;
            case "beat-platformer": BeatPlatformerRunsAndJumps(); break;
            case "drag-sim": DragSimThrottlesAndShifts(); break;
            case "car-handling": CarHandlingDrivesAndTurns(); break;
            case "verlet-rope": VerletRopeIsDragged(); break;
            case "ripple": RippleIsStirred(); break;
            case "snake": SnakeMovesAndTurns(); break;
            case "pokaplaya": PokaPlayaDealsAHand(); break;
            case "dans-card-games": DansCardGamesDealsCards(); break;
            default: Assert.Fail($"No gameplay check for demo '{id}'; add one with its script."); break;
        }
    }

    private static void PhonoJackRunsAndJumps()
    {
        // Relative checks only: ticket 42f644e9 changes the jump constants.
        const int jumpFrom = 130; // the script holds jump from here
        float yAtPress = float.NaN;
        bool jumped = false;
        var shell = Play("phonojack", afterStep: (frame, d) =>
        {
            var p = ((PhonoJackDemo)d).Player;
            if (frame == jumpFrom - 1) yAtPress = p.WorldY;
            // Only a jump gives an upward (negative) y speed here.
            if (frame >= jumpFrom) jumped |= p.YSpeed < 0f;
        });
        var demo = (PhonoJackDemo)shell.CurrentDemo!;
        Assert.Equal(PhonoJackScreen.Level, demo.Screen);
        Assert.True(demo.Player.WorldX > 400f, $"x {demo.Player.WorldX}, started at 400");
        Assert.True(jumped, $"no upward speed after the jump press (y at press {yAtPress}, now {demo.Player.WorldY}, state {demo.Player.State})");
        Assert.True(demo.Player.State == PhonoJackPlayerState.Jumping || demo.Player.YSpeed < 0f || demo.Player.WorldY < yAtPress,
            $"not in the air at the shot: state {demo.Player.State}, yspeed {demo.Player.YSpeed}, y {demo.Player.WorldY} vs {yAtPress}");
    }

    private static void GrappleGrannyLaunchesAndMoves()
    {
        // Each step's state, so a failure says when she hooked or went down (for retuning the script).
        int firstGrappleFrame = -1;
        string lastSteps = "";
        var shell = Play("grapple-granny", afterStep: (frame, d) =>
        {
            var g = ((GrappleGrannyDemo)d).Granny;
            if (g == null) return;
            if (firstGrappleFrame < 0 && g.State == GrannyFlightState.Grapple) firstGrappleFrame = frame;
            if (frame >= 60) lastSteps += $" [{frame}: {((GrappleGrannyDemo)d).GameState} {g.State} {g.Position}]";
        });
        var demo = (GrappleGrannyDemo)shell.CurrentDemo!;
        int shot = CaptureScripts.For("grapple-granny")!.ActionFrame;
        Assert.Equal(GrannyProgramState.Game, demo.ProgramState);
        Assert.NotEqual(GrannyGameState.Launch, demo.GameState);
        Assert.NotNull(demo.Granny);
        var granny = demo.Granny!;
        Assert.NotEqual(demo.Levels[0].Start, granny.Position);

        string at = $"at ActionFrame {shot}: game {demo.GameState}, granny {granny.State}, position {granny.Position}, " +
                    $"alive {granny.Alive}, first grapple frame {firstGrappleFrame}; steps:{lastSteps}";

        // Not dead/down (and not finished: still flying).
        Assert.True(granny.Alive, "Granny is down " + at);
        Assert.True(demo.GameState == GrannyGameState.Playing, "not playing " + at);

        // On the rope: the hook-attached state with a real rope to draw.
        Assert.True(granny.State == GrannyFlightState.Grapple, "not grappling " + at);
        Assert.True(granny.IsGrappling, "IsGrappling false " + at);
        Assert.NotNull(granny.Grapple);
        Assert.False(granny.Grapple!.Failed, "hook failed " + at);
        Assert.True(granny.Grapple.NumSegments > 2, $"rope of {granny.Grapple.NumSegments} segments " + at);

        // Above the floor: her bottom edge is clear of the first red pixel below her centre.
        var mask = demo.Levels[demo.CurrentLevel].Mask;
        int x = (int)granny.Position.X;
        Assert.InRange(x, 0, mask.Width - 1);
        int floorY = -1;
        for (int y = Math.Max(0, (int)granny.Position.Y); y < mask.Height; y++)
            if (mask.At(x, y) == GrannyLevelMask.Red) { floorY = y; break; }
        Assert.True(floorY >= 0, $"no red floor in column {x} " + at);
        Assert.True(granny.Position.Y + GrannyBody.Radius < floorY, $"not above the floor (red from y {floorY}) " + at);
    }

    private static void GoodOleGolfSwings()
    {
        const int releaseFrame = 46; // the script lets Space go here
        Vector2? atSwing = null;
        var shell = Play("good-ole-golf", afterStep: (frame, d) =>
        {
            if (frame == releaseFrame) atSwing = ((GoodOleGolfDemo)d).Ball?.Position;
        });
        var demo = (GoodOleGolfDemo)shell.CurrentDemo!;
        Assert.Equal(GolfProgramState.Game, demo.ProgramState);
        Assert.True(demo.Levels[0].NumberOfShots >= 1, $"shots {demo.Levels[0].NumberOfShots}, state {demo.GameState}");
        Assert.NotNull(atSwing);
        Assert.NotEqual(atSwing!.Value, demo.Ball!.Position);
        Assert.NotEqual(GolfGameState.ViewingLevel, demo.GameState);
    }

    private static void ShmupFlies()
    {
        var shell = Play("shmup");
        var demo = (ShmupDemo)shell.CurrentDemo!;
        Assert.NotEqual(360f, demo.PhonoPosition.Y); // starts at half the screen height
    }

    private static void BeatPlatformerRunsAndJumps()
    {
        const int jumpFrom = 90; // the script holds jump from here
        bool jumped = false;
        var shell = Play("beat-platformer", afterStep: (frame, d) =>
        {
            if (frame >= jumpFrom) jumped |= ((BeatPlatformerDemo)d).Player.YSpeed < 0f;
        });
        var demo = (BeatPlatformerDemo)shell.CurrentDemo!;
        Assert.True(demo.Player.X > BeatPlatformerDemo.PlayerStartX, $"x {demo.Player.X}");
        Assert.True(jumped, "no upward speed after the jump press");
    }

    private static void DragSimThrottlesAndShifts()
    {
        var shell = Play("drag-sim");
        var demo = (DragSimDemo)shell.CurrentDemo!;
        // Not the sign of the speed: a launch from rest can kick backwards first.
        Assert.NotEqual(0f, demo.Car.Speed);
        Assert.True(demo.Car.Gear >= 2, $"gear {demo.Car.Gear}");
        Assert.True(demo.SmoothedRpm > 0f, $"rpm {demo.SmoothedRpm}");
    }

    private static void CarHandlingDrivesAndTurns()
    {
        Vector2 start = default;
        bool steered = false;
        var shell = Play("car-handling",
            afterStep: (frame, d) => steered |= ((CarHandlingDemo)d).World!.Model.SteerAngle != 0f,
            atLaunch: d => start = ((CarHandlingDemo)d).World!.Body.Position);
        var demo = (CarHandlingDemo)shell.CurrentDemo!;
        try
        {
            var at = demo.World!.Body.Position;
            Assert.True(Vector2.Distance(start, at) > 0.5f, $"car at {at}, started at {start}");
            Assert.True(steered, "the front wheels never turned");
        }
        finally
        {
            demo.Unload();
        }
    }

    private static void VerletRopeIsDragged()
    {
        var idle = (VerletRopeDemo)Play("verlet-rope", scripted: false).CurrentDemo!;
        var demo = (VerletRopeDemo)Play("verlet-rope").CurrentDemo!;
        var a = new Vector2(idle.Rope.End.XCurrent, idle.Rope.End.YCurrent);
        var b = new Vector2(demo.Rope.End.XCurrent, demo.Rope.End.YCurrent);
        Assert.True(Vector2.Distance(a, b) > 1f, $"ball at {b}, idle run at {a}");
    }

    private static void RippleIsStirred()
    {
        // Clicks draw no Random, so the rain is the same in both runs and only the clicks differ.
        var idle = (RippleDemo)Play("ripple", scripted: false).CurrentDemo!;
        var demo = (RippleDemo)Play("ripple").CurrentDemo!;
        Assert.NotEqual(idle.Sim.Current.ToArray(), demo.Sim.Current.ToArray());
    }

    private static void SnakeMovesAndTurns()
    {
        (int X, int Y) start = default;
        var demo = (SnakeDemo)Play("snake", atLaunch: d => start = ((SnakeDemo)d).Cells[0]).CurrentDemo!;
        Assert.False(demo.IsGameOver);
        Assert.NotEqual(start, demo.Cells[0]);
        Assert.NotEqual(SnakeDemo.Heading.Right, demo.CurrentHeading);
    }

    private static void PokaPlayaDealsAHand()
    {
        var demo = (PokaPlayaDemo)Play("pokaplaya").CurrentDemo!;
        Assert.NotEqual(PokaPlayaDemo.Phase.Bet, demo.CurrentPhase);
        Assert.True(demo.CurrentBet > 0, $"bet {demo.CurrentBet}");
    }

    private static void DansCardGamesDealsCards()
    {
        var demo = (DansCardGamesDemo)Play("dans-card-games").CurrentDemo!;
        // Every card starts stacked at (0,0).
        int moved = demo.DrawOrder.Count(c => demo.PositionOf(c) != Vector2.Zero);
        Assert.True(moved >= 1, "no card left the stack");
    }
}
