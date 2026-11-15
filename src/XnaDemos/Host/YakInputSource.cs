using System.Numerics;
using System.Reflection;
using Yak2D;
using Fw = XnaDemos.Framework;

namespace XnaDemos.Host;

/// <summary>
/// Yak2D <see cref="IInput"/> to <see cref="Fw.IInputSource"/>: keys, mouse (window pixels), a
/// running wheel total and the first connected gamepad. Refresh once per Yak2D update.
/// <para>
/// Only some Yak2D enum member names are confirmed (BH YakHost: Enter, Escape, Left, Right, Up,
/// Space, F1-F3, F11, AltLeft; gamepad Start, Back, A, Y, DPad*, LeftStick, RightStick; axes LeftX,
/// LeftY). The rest are looked up by name at startup from a list of likely spellings, so a wrong
/// guess leaves that one input dead (reported once on stderr) instead of breaking the build.
/// </para>
/// </summary>
internal sealed class YakInputSource : Fw.IInputSource
{
    private static readonly Dictionary<Fw.Key, KeyCode> KeyMap = BuildMap<Fw.Key, KeyCode>(KeyNames, "key");
    private static readonly Dictionary<Fw.PadButton, GamepadButton> PadMap = BuildMap<Fw.PadButton, GamepadButton>(PadNames, "gamepad button");
    private static readonly Dictionary<Fw.MouseButton, MouseButton> MouseMap = BuildMap<Fw.MouseButton, MouseButton>(b => new[] { b.ToString() }, "mouse button");
    private static readonly GamepadAxis? RightX = FindEnum<GamepadAxis>("RightX");
    private static readonly GamepadAxis? RightY = FindEnum<GamepadAxis>("RightY");
    private static readonly GamepadAxis? TriggerLeft = FindEnum<GamepadAxis>("TriggerLeft", "LeftTrigger");
    private static readonly GamepadAxis? TriggerRight = FindEnum<GamepadAxis>("TriggerRight", "RightTrigger");

    // Provisional: the wheel member of IInput is not in the playbook, so it is found by name
    // (a float or Vector2 property containing "Wheel"; per-update delta assumed). None found = 0.
    private static readonly PropertyInfo? WheelProperty = typeof(IInput).GetProperties()
        .FirstOrDefault(p => p.Name.Contains("Wheel", StringComparison.OrdinalIgnoreCase)
                             && (p.PropertyType == typeof(float) || p.PropertyType == typeof(Vector2)));

    private IInput? _input;
    private int? _pad;

    public Vector2 MousePosition { get; private set; }
    public float MouseWheelTotal { get; private set; }
    public Vector2 LeftStick { get; private set; }
    public Vector2 RightStick { get; private set; }
    public float LeftTrigger { get; private set; }
    public float RightTrigger { get; private set; }

    public void Refresh(IInput input)
    {
        _input = input;

        var mp = input.MousePosition;
        MousePosition = new Vector2(mp.X, mp.Y);

        if (WheelProperty != null)
        {
            MouseWheelTotal += WheelProperty.GetValue(input) switch
            {
                float f => f,
                Vector2 v => v.Y,
                _ => 0f,
            };
        }

        _pad = null;
        foreach (var id in input.ConnectedGamepadIds())
        {
            _pad = id;
            break;
        }

        if (_pad is int p)
        {
            // SDL reports stick Y down-positive, which is what InputFrame wants (screen space).
            LeftStick = new Vector2(input.GamepadAxisValue(p, GamepadAxis.LeftX), input.GamepadAxisValue(p, GamepadAxis.LeftY));
            RightStick = new Vector2(Axis(input, p, RightX), Axis(input, p, RightY));
            LeftTrigger = Axis(input, p, TriggerLeft);
            RightTrigger = Axis(input, p, TriggerRight);
        }
        else
        {
            LeftStick = Vector2.Zero;
            RightStick = Vector2.Zero;
            LeftTrigger = 0f;
            RightTrigger = 0f;
        }
    }

    public bool IsKeyDown(Fw.Key key) =>
        _input != null && KeyMap.TryGetValue(key, out var code) && _input.IsKeyCurrentlyPressed(code);

    public bool IsMouseButtonDown(Fw.MouseButton button) =>
        _input != null && MouseMap.TryGetValue(button, out var b) && _input.IsMouseCurrentlyPressed(b);

    public bool IsPadButtonDown(Fw.PadButton button) =>
        _input != null && _pad is int p && PadMap.TryGetValue(button, out var b) && _input.IsGamepadButtonCurrentlyPressed(p, b);

    private static float Axis(IInput input, int pad, GamepadAxis? axis) =>
        axis is GamepadAxis a ? input.GamepadAxisValue(pad, a) : 0f;

    private static IEnumerable<string> KeyNames(Fw.Key k)
    {
        if (k >= Fw.Key.D0 && k <= Fw.Key.D9)
        {
            int n = k - Fw.Key.D0;
            return new[] { $"Number{n}", $"D{n}", $"Num{n}", $"Digit{n}", $"Key{n}" };
        }
        return k switch
        {
            Fw.Key.LeftShift => new[] { "ShiftLeft", "LShift", "LeftShift" },
            Fw.Key.RightShift => new[] { "ShiftRight", "RShift", "RightShift" },
            Fw.Key.LeftCtrl => new[] { "ControlLeft", "LControl", "LeftControl", "CtrlLeft", "LeftCtrl" },
            Fw.Key.RightCtrl => new[] { "ControlRight", "RControl", "RightControl", "CtrlRight", "RightCtrl" },
            Fw.Key.Enter => new[] { "Enter", "Return" },
            _ => new[] { k.ToString() },
        };
    }

    private static IEnumerable<string> PadNames(Fw.PadButton b) => b switch
    {
        Fw.PadButton.LeftShoulder => new[] { "LeftShoulder", "LeftBumper", "ShoulderLeft" },
        Fw.PadButton.RightShoulder => new[] { "RightShoulder", "RightBumper", "ShoulderRight" },
        _ => new[] { b.ToString() },
    };

    private static TYak? FindEnum<TYak>(params string[] names) where TYak : struct, Enum
    {
        foreach (var name in names)
        {
            if (Enum.TryParse<TYak>(name, ignoreCase: false, out var v) && Enum.IsDefined(v)) return v;
        }
        return null;
    }

    private static Dictionary<TOurs, TYak> BuildMap<TOurs, TYak>(Func<TOurs, IEnumerable<string>> names, string what)
        where TOurs : struct, Enum where TYak : struct, Enum
    {
        var map = new Dictionary<TOurs, TYak>();
        var missing = new List<string>();
        foreach (var ours in Enum.GetValues<TOurs>())
        {
            var found = FindEnum<TYak>(names(ours).ToArray());
            if (found is TYak y) map[ours] = y;
            else missing.Add(ours.ToString());
        }
        if (missing.Count > 0)
            Console.Error.WriteLine($"Input: no Yak2D {what} found for {string.Join(", ", missing)}; those stay up.");
        return map;
    }
}
