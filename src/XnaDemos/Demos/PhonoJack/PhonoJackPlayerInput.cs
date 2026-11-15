using XnaDemos.Framework;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The held / pressed / released inputs PhonoJackPlatformer.ProcessInput reads
/// (PhonoJackPlatformer.cs:645-832), with no device types, so tests can drive the player directly.
/// <c>default</c> is "no input".
/// </summary>
/// <param name="Left">Keyboard-style left held (Keys.Left, :649, :667-676, :719).</param>
/// <param name="Right">Keyboard-style right held (Keys.Right, :649, :667-676, :720).</param>
/// <param name="StickX">GetGamePadLeftStickX, -1..1 (:649, :658-663, :716).</param>
/// <param name="JumpDown">Jump held: the ground jump (:758) and the boost (:807).</param>
/// <param name="JumpPressed">Jump went down this step: the wall jump (:782).</param>
/// <param name="JumpReleased">Jump came up this step: stops the boost (:822).</param>
/// <param name="FastDown">Fast-acceleration button held (:830).</param>
/// <param name="FastPressed">Fast-acceleration button went down (:829).</param>
/// <param name="FastReleased">Fast-acceleration button came up (:831).</param>
public readonly record struct PhonoJackPlayerInput(
    bool Left,
    bool Right,
    float StickX,
    bool JumpDown,
    bool JumpPressed,
    bool JumpReleased,
    bool FastDown,
    bool FastPressed,
    bool FastReleased)
{
    /// <summary>
    /// Jump keys: Space/Z/Up. The original's jump key X (PhonoJackPlatformer.cs:758) now drives the
    /// fast acceleration instead (see <see cref="FastKeys"/>).
    /// </summary>
    private static readonly Key[] JumpKeys = { Key.Space, Key.Z, Key.Up };
    /// <summary>Jump buttons: pad A plus the original's pad B (PhonoJackPlatformer.cs:758).</summary>
    private static readonly PadButton[] JumpButtons = { PadButton.A, PadButton.B };
    /// <summary>
    /// Fast acceleration. The original used Z / pad A (PhonoJackPlatformer.cs:829-831, which name no
    /// other binding); those jump here, so it moves to Left Shift (Right Shift too) / X and pad X.
    /// </summary>
    private static readonly Key[] FastKeys = { Key.LeftShift, Key.RightShift, Key.X };
    private static readonly PadButton[] FastButtons = { PadButton.X };

    /// <summary>
    /// Maps one step's devices: arrows/A-D and the D-pad run (the D-pad is an addition; the original
    /// had keys and the stick only), the left stick X as reported (the original's dead zone lived in
    /// InputHandler.cs, which is not in legacy/).
    /// </summary>
    public static PhonoJackPlayerInput From(InputFrame input)
    {
        bool jumpDown = AnyDown(input, JumpKeys, JumpButtons);
        bool fastDown = AnyDown(input, FastKeys, FastButtons);
        return new PhonoJackPlayerInput(
            Left: input.IsDown(Key.Left) || input.IsDown(Key.A) || input.IsDown(PadButton.DPadLeft),
            Right: input.IsDown(Key.Right) || input.IsDown(Key.D) || input.IsDown(PadButton.DPadRight),
            StickX: input.LeftStick.X,
            JumpDown: jumpDown,
            JumpPressed: AnyPressed(input, JumpKeys, JumpButtons),
            // Released once no jump input is down any more after one was.
            JumpReleased: !jumpDown && AnyReleased(input, JumpKeys, JumpButtons),
            FastDown: fastDown,
            FastPressed: AnyPressed(input, FastKeys, FastButtons),
            FastReleased: !fastDown && AnyReleased(input, FastKeys, FastButtons));
    }

    private static bool AnyDown(InputFrame input, Key[] keys, PadButton[] buttons)
    {
        foreach (var k in keys) if (input.IsDown(k)) return true;
        foreach (var b in buttons) if (input.IsDown(b)) return true;
        return false;
    }

    private static bool AnyPressed(InputFrame input, Key[] keys, PadButton[] buttons)
    {
        foreach (var k in keys) if (input.WasPressed(k)) return true;
        foreach (var b in buttons) if (input.WasPressed(b)) return true;
        return false;
    }

    private static bool AnyReleased(InputFrame input, Key[] keys, PadButton[] buttons)
    {
        foreach (var k in keys) if (input.WasReleased(k)) return true;
        foreach (var b in buttons) if (input.WasReleased(b)) return true;
        return false;
    }
}
