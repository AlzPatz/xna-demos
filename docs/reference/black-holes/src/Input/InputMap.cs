namespace GameTest;

/// <summary>One row of the input table: an action, how it fires, and its keyboard and pad bindings.</summary>
public sealed record InputBinding(InputAction Action, InputKind Kind, Key[] Keys, PadButton[] Buttons);

/// <summary>
/// Maps raw device state to logical actions. <see cref="Step"/> is called once per fixed step;
/// each action's down/up edge is worked out from the previous and current step.
/// </summary>
public sealed class InputMap
{
    public const float StickXDeadzone = 0.3f;
    public const float StickYThreshold = 0.2f;

    /// <summary>
    /// The binding table (line numbers into legacy/GravityWell.cs). Stick and Alt+Enter
    /// conditions are handled in <see cref="ComputeDown"/>.
    /// </summary>
    public static readonly IReadOnlyList<InputBinding> Bindings = new InputBinding[]
    {
        new(InputAction.Start, InputKind.Press, [Key.Enter], [PadButton.Start]),                       // 785
        new(InputAction.Exit, InputKind.Press, [Key.Escape], [PadButton.Back]),                        // 779, 862
        new(InputAction.ToggleFullscreen, InputKind.Press, [Key.F11, Key.F1], []),                      // 1038-1043 (+ Alt+Enter)
        new(InputAction.SpinLeft, InputKind.Held, [Key.Left], []),                                      // 1142-1178 (+ stick X)
        new(InputAction.SpinRight, InputKind.Held, [Key.Right], []),                                    // 1142-1178 (+ stick X)
        new(InputAction.Thrust, InputKind.Held, [Key.Up], []),                                          // 1181-1252 (+ stick Y)
        new(InputAction.Fire, InputKind.Held, [Key.Space], [PadButton.A]),                              // 1258-1351
        new(InputAction.AsteroidTargetZero, InputKind.Held, [Key.Home], []),                            // 1093
        new(InputAction.AddBlackHole, InputKind.Release, [Key.OemPlus], [PadButton.DPadUp]),            // 871-938, 963-1034
        new(InputAction.RemoveBlackHole, InputKind.Release, [Key.OemMinus], [PadButton.DPadDown]),      // 941-958
        new(InputAction.AsteroidTargetUp, InputKind.Release, [Key.PageUp], [PadButton.DPadRight]),      // 1080-1090
        new(InputAction.AsteroidTargetDown, InputKind.Release, [Key.PageDown], [PadButton.DPadLeft]),   // 1080-1090
        new(InputAction.DetonateAll, InputKind.Release, [Key.End], [PadButton.Y]),                      // 1096-1102
        new(InputAction.ToggleControlAssist, InputKind.Release, [Key.F2], [PadButton.LeftStick]),       // 1047-1077
        new(InputAction.ToggleNebula, InputKind.Release, [Key.F3], [PadButton.RightStick]),             // 1105-1135
    };

    private static readonly int ActionCount = Enum.GetValues<InputAction>().Length;
    private static readonly InputBinding[] ByAction = BuildByAction();

    private bool[] _prev = new bool[ActionCount];
    private bool[] _cur = new bool[ActionCount];
    private bool _prevKeyLeft, _curKeyLeft, _prevKeyRight, _curKeyRight, _curKeyUp, _curKeyFire;

    /// <summary>Left-stick spin value, (x - 0.3*sign x) beyond the 0.3 deadzone, else 0.</summary>
    public float SpinValue { get; private set; }

    /// <summary>Left-stick thrust value, (y - 0.2) beyond 0.2, else 0.</summary>
    public float ThrustValue { get; private set; }

    /// <summary>Keyboard Left went up this step (clears IsTurnThrust, legacy 1148-1153).</summary>
    public bool KeyLeftReleased => _prevKeyLeft && !_curKeyLeft;

    /// <summary>Keyboard Right went up this step (clears IsTurnThrust, legacy 1148-1153).</summary>
    public bool KeyRightReleased => _prevKeyRight && !_curKeyRight;

    /// <summary>Keyboard Left is down this step. Raw key only; SpinLeft also fires from the stick.</summary>
    public bool KeyLeftDown => _curKeyLeft;

    /// <summary>Keyboard Right is down this step. Raw key only; SpinRight also fires from the stick.</summary>
    public bool KeyRightDown => _curKeyRight;

    /// <summary>Keyboard Up is down this step. Raw key only; Thrust also fires from the stick.</summary>
    public bool KeyUpDown => _curKeyUp;

    /// <summary>Keyboard Space is down this step. Raw key only; Fire also fires from pad A.</summary>
    public bool KeyFireDown => _curKeyFire;

    public static InputKind KindOf(InputAction a) => ByAction[(int)a].Kind;

    public static float StickX(float x) => Math.Abs(x) > StickXDeadzone ? x - StickXDeadzone * Math.Sign(x) : 0f;

    public static float StickY(float y) => y > StickYThreshold ? y - StickYThreshold : 0f;

    /// <summary>Reads the source once; call once per fixed step.</summary>
    public void Step(IInputSource s)
    {
        (_prev, _cur) = (_cur, _prev);
        for (int i = 0; i < ActionCount; i++)
            _cur[i] = ComputeDown(ByAction[i], s);

        _prevKeyLeft = _curKeyLeft;
        _prevKeyRight = _curKeyRight;
        _curKeyLeft = s.IsKeyDown(Key.Left);
        _curKeyRight = s.IsKeyDown(Key.Right);
        _curKeyUp = s.IsKeyDown(Key.Up);
        _curKeyFire = s.IsKeyDown(Key.Space);

        SpinValue = StickX(s.LeftStickX);
        ThrustValue = StickY(s.LeftStickY);
    }

    public bool IsDown(InputAction a) => _cur[(int)a];

    public bool WasPressed(InputAction a) => _cur[(int)a] && !_prev[(int)a];

    public bool WasReleased(InputAction a) => !_cur[(int)a] && _prev[(int)a];

    /// <summary>Whether the action fires this step, according to its kind.</summary>
    public bool Fired(InputAction a) => KindOf(a) switch
    {
        InputKind.Press => WasPressed(a),
        InputKind.Held => IsDown(a),
        _ => WasReleased(a),
    };

    private static bool ComputeDown(InputBinding b, IInputSource s)
    {
        bool alt = s.IsKeyDown(Key.LeftAlt) || s.IsKeyDown(Key.RightAlt);

        bool down = false;
        foreach (var k in b.Keys)
        {
            // Alt+Enter is the fullscreen toggle, so Enter does not count as Start while Alt is down.
            if (b.Action == InputAction.Start && k == Key.Enter && alt) continue;
            if (s.IsKeyDown(k)) { down = true; break; }
        }
        if (!down)
        {
            foreach (var p in b.Buttons)
            {
                if (s.IsPadButtonDown(p)) { down = true; break; }
            }
        }

        return down || b.Action switch
        {
            InputAction.ToggleFullscreen => alt && s.IsKeyDown(Key.Enter),
            InputAction.SpinLeft => s.LeftStickX < -StickXDeadzone,
            InputAction.SpinRight => s.LeftStickX > StickXDeadzone,
            InputAction.Thrust => s.LeftStickY > StickYThreshold,
            _ => false,
        };
    }

    private static InputBinding[] BuildByAction()
    {
        var arr = new InputBinding[ActionCount];
        foreach (var b in Bindings) arr[(int)b.Action] = b;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] is null) throw new InvalidOperationException($"No binding for {(InputAction)i}");
        }
        return arr;
    }
}
