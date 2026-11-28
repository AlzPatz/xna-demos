using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Capture;

/// <summary>
/// The --capture --script input: one frame of a <see cref="CaptureScript"/>, set with
/// <see cref="Prepare"/> before each fixed step. Keyboard and mouse only: pad buttons are never
/// down, sticks, triggers and the wheel stay at rest. The script's mouse is in the demo's virtual
/// pixels and is handed out in window pixels (the inverse of <see cref="Letterbox.WindowToVirtual"/>),
/// so the shell's input step turns it back into the same virtual point.
/// </summary>
public sealed class ScriptedInputSource : IInputSource
{
    private readonly HashSet<Key> _keys = new();
    private readonly HashSet<MouseButton> _buttons = new();

    /// <summary>
    /// Takes <paramref name="frame"/> of <paramref name="script"/> (nothing held if it is null)
    /// for a window of <paramref name="windowWidth"/> x <paramref name="windowHeight"/> showing
    /// a demo of <paramref name="virtualSize"/>.
    /// </summary>
    public void Prepare(CaptureScript? script, int frame, int windowWidth, int windowHeight, Size virtualSize)
    {
        _keys.Clear();
        _buttons.Clear();
        var virtualMouse = Vector2.Zero;
        if (script != null)
        {
            var f = script.At(frame);
            _keys.UnionWith(f.Keys);
            _buttons.UnionWith(f.Buttons);
            virtualMouse = f.Mouse;
        }
        MousePosition = VirtualToWindow(virtualMouse, windowWidth, windowHeight, virtualSize);
    }

    /// <summary>Virtual pixels to window pixels: rect origin + v * rect size / virtual size.</summary>
    public static Vector2 VirtualToWindow(Vector2 v, int windowWidth, int windowHeight, Size virtualSize)
    {
        int vw = virtualSize.Width, vh = virtualSize.Height;
        var r = Letterbox.Compute(windowWidth, windowHeight, vw, vh);
        if (r.Width <= 0 || r.Height <= 0) return Vector2.Zero;
        return new Vector2(r.X + v.X * r.Width / vw, r.Y + v.Y * r.Height / vh);
    }

    public bool IsKeyDown(Key key) => _keys.Contains(key);
    public bool IsMouseButtonDown(MouseButton button) => _buttons.Contains(button);
    public Vector2 MousePosition { get; private set; }
    public float MouseWheelTotal => 0f;
    public bool IsPadButtonDown(PadButton button) => false;
    public Vector2 LeftStick => Vector2.Zero;
    public Vector2 RightStick => Vector2.Zero;
    public float LeftTrigger => 0f;
    public float RightTrigger => 0f;
}
