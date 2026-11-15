using System.Drawing;
using System.Numerics;

namespace XnaDemos.Framework;

/// <summary>Keyboard keys a demo can read. Our own type so demos stay free of the host library.</summary>
public enum Key
{
    A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    Left, Right, Up, Down,
    Space, Enter, Escape,
    LeftShift, RightShift,
    LeftCtrl, RightCtrl,
    Tab,
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
}

public enum MouseButton
{
    Left,
    Right,
    Middle,
}

/// <summary>Gamepad 1 buttons.</summary>
public enum PadButton
{
    A, B, X, Y,
    Start, Back,
    LeftShoulder, RightShoulder,
    LeftStick, RightStick,
    DPadUp, DPadDown, DPadLeft, DPadRight,
}

/// <summary>
/// Raw device state, read once per fixed step. Mouse in window pixels; the wheel is a running
/// total (so several steps in one frame don't count one notch twice); sticks -1..1 with Y
/// down-positive (screen space, as SDL reports it); triggers 0..1.
/// </summary>
public interface IInputSource
{
    bool IsKeyDown(Key key);
    bool IsMouseButtonDown(MouseButton button);
    Vector2 MousePosition { get; }
    float MouseWheelTotal { get; }
    bool IsPadButtonDown(PadButton button);
    Vector2 LeftStick { get; }
    Vector2 RightStick { get; }
    float LeftTrigger { get; }
    float RightTrigger { get; }
}

/// <summary>
/// One fixed step's input: what is down, and what went down or up since the previous step.
/// Mouse position is in the demo's virtual pixels.
/// </summary>
public sealed class InputFrame
{
    internal static readonly int KeyCount = Enum.GetValues<Key>().Length;
    internal static readonly int MouseCount = Enum.GetValues<MouseButton>().Length;
    internal static readonly int PadCount = Enum.GetValues<PadButton>().Length;

    private readonly bool[] _prevKeys, _curKeys, _prevMouse, _curMouse, _prevPad, _curPad;

    internal InputFrame(bool[] prevKeys, bool[] curKeys, bool[] prevMouse, bool[] curMouse,
                        bool[] prevPad, bool[] curPad, Vector2 mousePosition, float wheelDelta,
                        Vector2 leftStick, Vector2 rightStick, float leftTrigger, float rightTrigger)
    {
        _prevKeys = prevKeys;
        _curKeys = curKeys;
        _prevMouse = prevMouse;
        _curMouse = curMouse;
        _prevPad = prevPad;
        _curPad = curPad;
        MousePosition = mousePosition;
        WheelDelta = wheelDelta;
        LeftStick = leftStick;
        RightStick = rightStick;
        LeftTrigger = leftTrigger;
        RightTrigger = rightTrigger;
    }

    /// <summary>Nothing down, nothing changed, mouse at (0,0).</summary>
    public static InputFrame None { get; } = new(
        new bool[KeyCount], new bool[KeyCount], new bool[MouseCount], new bool[MouseCount],
        new bool[PadCount], new bool[PadCount], Vector2.Zero, 0f, Vector2.Zero, Vector2.Zero, 0f, 0f);

    public bool IsDown(Key k) => _curKeys[(int)k];
    public bool WasPressed(Key k) => _curKeys[(int)k] && !_prevKeys[(int)k];
    public bool WasReleased(Key k) => !_curKeys[(int)k] && _prevKeys[(int)k];

    public bool IsDown(MouseButton b) => _curMouse[(int)b];
    public bool WasPressed(MouseButton b) => _curMouse[(int)b] && !_prevMouse[(int)b];
    public bool WasReleased(MouseButton b) => !_curMouse[(int)b] && _prevMouse[(int)b];

    public bool IsDown(PadButton b) => _curPad[(int)b];
    public bool WasPressed(PadButton b) => _curPad[(int)b] && !_prevPad[(int)b];
    public bool WasReleased(PadButton b) => !_curPad[(int)b] && _prevPad[(int)b];

    /// <summary>Mouse in the demo's virtual pixels (window, then letterbox, then virtual).</summary>
    public Vector2 MousePosition { get; }

    /// <summary>Wheel notches since the previous step; positive = away from the user.</summary>
    public float WheelDelta { get; }

    /// <summary>-1..1, Y down-positive like XNA screen space.</summary>
    public Vector2 LeftStick { get; }

    /// <summary>-1..1, Y down-positive like XNA screen space.</summary>
    public Vector2 RightStick { get; }

    public float LeftTrigger { get; }
    public float RightTrigger { get; }
}

/// <summary>
/// Keeps the previous and current device state per fixed step (BH InputMap): call
/// <see cref="Step"/> once per step and pass the frame it returns to the demo.
/// </summary>
public sealed class InputTracker
{
    private bool[] _prevKeys = new bool[InputFrame.KeyCount];
    private bool[] _curKeys = new bool[InputFrame.KeyCount];
    private bool[] _prevMouse = new bool[InputFrame.MouseCount];
    private bool[] _curMouse = new bool[InputFrame.MouseCount];
    private bool[] _prevPad = new bool[InputFrame.PadCount];
    private bool[] _curPad = new bool[InputFrame.PadCount];
    private float _lastWheelTotal;
    private bool _first = true;

    public InputFrame Step(IInputSource source, LetterboxRect letterbox, Size virtualSize)
    {
        (_prevKeys, _curKeys) = (_curKeys, _prevKeys);
        (_prevMouse, _curMouse) = (_curMouse, _prevMouse);
        (_prevPad, _curPad) = (_curPad, _prevPad);

        for (int i = 0; i < _curKeys.Length; i++) _curKeys[i] = source.IsKeyDown((Key)i);
        for (int i = 0; i < _curMouse.Length; i++) _curMouse[i] = source.IsMouseButtonDown((MouseButton)i);
        for (int i = 0; i < _curPad.Length; i++) _curPad[i] = source.IsPadButtonDown((PadButton)i);

        float wheelTotal = source.MouseWheelTotal;
        float wheelDelta = _first ? 0f : wheelTotal - _lastWheelTotal;
        _lastWheelTotal = wheelTotal;
        _first = false;

        var mouse = Letterbox.WindowToVirtual(source.MousePosition, letterbox, virtualSize);

        return new InputFrame(
            (bool[])_prevKeys.Clone(), (bool[])_curKeys.Clone(),
            (bool[])_prevMouse.Clone(), (bool[])_curMouse.Clone(),
            (bool[])_prevPad.Clone(), (bool[])_curPad.Clone(),
            mouse, wheelDelta, source.LeftStick, source.RightStick, source.LeftTrigger, source.RightTrigger);
    }
}
