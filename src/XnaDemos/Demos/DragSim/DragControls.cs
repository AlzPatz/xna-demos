using XnaDemos.Demos.DragSim.Physics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.DragSim;

/// <summary>
/// Keyboard and pad to <see cref="DragInput"/>. The pad mapping is the original's
/// (Game1.cs:175-216). Game1.cs reads only the gamepad: the keyboard bindings, the 0.5 half clutch on
/// C and R = reset come from the ticket, not the original. Keyboard and pad combine by taking the
/// larger value.
/// </summary>
internal static class DragControls
{
    /// <summary>Clutch pressed amount while C is held (ticket: "C = half clutch"; 0.5 is provisional).</summary>
    public const float HalfClutch = 0.5f;

    public static DragInput Read(InputFrame f)
    {
        // Game1.cs:185: right trigger
        float throttle = Math.Max(f.IsDown(Key.W) || f.IsDown(Key.Up) ? 1.0f : 0.0f, f.RightTrigger);

        // Game1.cs:193: left trigger
        float brake = Math.Max(f.IsDown(Key.S) || f.IsDown(Key.Down) ? 1.0f : 0.0f, f.LeftTrigger);

        float keyClutch = f.IsDown(Key.Space) || f.IsDown(Key.LeftShift) || f.IsDown(Key.RightShift)
            ? 1.0f
            : (f.IsDown(Key.C) ? HalfClutch : 0.0f);
        // Game1.cs:186-190: engagement = 1 - Y for XNA stick Y >= 0, else 1, so pressed = max(0, Y).
        // XNA's stick Y is up-positive; the framework's is down-positive, hence the minus.
        float padClutch = Math.Max(0.0f, -f.LeftStick.Y);
        float clutch = Math.Max(keyClutch, padClutch);

        // Game1.cs:196-203, :213: pad B = gear up on the press edge
        bool gearUp = f.WasPressed(Key.E) || f.WasPressed(Key.A) || f.WasPressed(PadButton.B);
        // Game1.cs:204-211, :214: pad A = gear down on the press edge
        bool gearDown = f.WasPressed(Key.Q) || f.WasPressed(Key.Z) || f.WasPressed(PadButton.A);

        // Game1.cs:178-179: left shoulder held = boost
        bool boost = f.IsDown(Key.B) || f.IsDown(PadButton.LeftShoulder);

        return new DragInput(throttle, brake, clutch, gearUp, gearDown, boost);
    }

    /// <summary>R starts again from rest (ticket; not in the original).</summary>
    public static bool ResetPressed(InputFrame f) => f.WasPressed(Key.R);
}
