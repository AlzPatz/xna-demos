namespace GameTest;

/// <summary>Keyboard keys the game reads. Our own type so game logic stays free of Yak2D.</summary>
public enum Key
{
    Enter,
    Escape,
    Left,
    Right,
    Up,
    Space,
    OemPlus,
    OemMinus,
    PageUp,
    PageDown,
    Home,
    End,
    F1,
    F2,
    F3,
    F11,
    LeftAlt,
    RightAlt,
}

/// <summary>Player-one gamepad buttons the game reads.</summary>
public enum PadButton
{
    Start,
    Back,
    A,
    Y,
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight,
    LeftStick,
    RightStick,
}

public enum InputAction
{
    Start,
    Exit,
    SpinLeft,
    SpinRight,
    Thrust,
    Fire,
    AddBlackHole,
    RemoveBlackHole,
    AsteroidTargetUp,
    AsteroidTargetDown,
    AsteroidTargetZero,
    DetonateAll,
    ToggleControlAssist,
    ToggleNebula,
    ToggleFullscreen,
}

public enum InputKind
{
    /// <summary>Fires on the step the binding goes from up to down.</summary>
    Press,
    /// <summary>Fires every step while the binding is down.</summary>
    Held,
    /// <summary>Fires on the step the binding goes from down to up (the original's oldstate compare).</summary>
    Release,
}

/// <summary>
/// Raw device state. Sticks follow the XNA convention: values in -1..1, Y up is positive.
/// </summary>
public interface IInputSource
{
    bool IsKeyDown(Key k);
    bool IsPadButtonDown(PadButton b);
    float LeftStickX { get; }
    float LeftStickY { get; }
}
