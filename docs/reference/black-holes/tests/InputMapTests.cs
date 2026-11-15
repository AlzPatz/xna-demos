using GameTest;

namespace BlackHolesAndAssSteriods.Tests;

internal sealed class FakeInputSource : IInputSource
{
    public HashSet<Key> Keys { get; } = new();
    public HashSet<PadButton> Buttons { get; } = new();
    public float LeftStickX { get; set; }
    public float LeftStickY { get; set; }

    public bool IsKeyDown(Key k) => Keys.Contains(k);
    public bool IsPadButtonDown(PadButton b) => Buttons.Contains(b);

    public void Clear()
    {
        Keys.Clear();
        Buttons.Clear();
        LeftStickX = 0f;
        LeftStickY = 0f;
    }
}

public class InputMapTests
{
    private const int HeldSteps = 5;

    // The ticket's table, written out independently of InputMap.Bindings.
    public static TheoryData<InputAction, Key> ReleaseKeys => new()
    {
        { InputAction.AddBlackHole, Key.OemPlus },
        { InputAction.RemoveBlackHole, Key.OemMinus },
        { InputAction.AsteroidTargetUp, Key.PageUp },
        { InputAction.AsteroidTargetDown, Key.PageDown },
        { InputAction.DetonateAll, Key.End },
        { InputAction.ToggleControlAssist, Key.F2 },
        { InputAction.ToggleNebula, Key.F3 },
    };

    public static TheoryData<InputAction, PadButton> ReleaseButtons => new()
    {
        { InputAction.AddBlackHole, PadButton.DPadUp },
        { InputAction.RemoveBlackHole, PadButton.DPadDown },
        { InputAction.AsteroidTargetUp, PadButton.DPadRight },
        { InputAction.AsteroidTargetDown, PadButton.DPadLeft },
        { InputAction.DetonateAll, PadButton.Y },
        { InputAction.ToggleControlAssist, PadButton.LeftStick },
        { InputAction.ToggleNebula, PadButton.RightStick },
    };

    public static TheoryData<InputAction, Key> HeldKeys => new()
    {
        { InputAction.SpinLeft, Key.Left },
        { InputAction.SpinRight, Key.Right },
        { InputAction.Thrust, Key.Up },
        { InputAction.Fire, Key.Space },
        { InputAction.AsteroidTargetZero, Key.Home },
    };

    public static TheoryData<InputAction, Key> PressKeys => new()
    {
        { InputAction.Start, Key.Enter },
        { InputAction.Exit, Key.Escape },
        { InputAction.ToggleFullscreen, Key.F11 },
        { InputAction.ToggleFullscreen, Key.F1 },
    };

    public static TheoryData<InputAction, PadButton> PressButtons => new()
    {
        { InputAction.Start, PadButton.Start },
        { InputAction.Exit, PadButton.Back },
    };

    [Theory]
    [MemberData(nameof(ReleaseKeys))]
    public void ReleaseKeyFiresOnceOnUpStep(InputAction action, Key key)
    {
        var src = new FakeInputSource();
        src.Keys.Add(key);
        AssertReleaseSequence(src, action, () => src.Keys.Remove(key));
    }

    [Theory]
    [MemberData(nameof(ReleaseButtons))]
    public void ReleaseButtonFiresOnceOnUpStep(InputAction action, PadButton button)
    {
        var src = new FakeInputSource();
        src.Buttons.Add(button);
        AssertReleaseSequence(src, action, () => src.Buttons.Remove(button));
    }

    private static void AssertReleaseSequence(FakeInputSource src, InputAction action, Action release)
    {
        var map = new InputMap();
        Assert.Equal(InputKind.Release, InputMap.KindOf(action));
        for (int i = 0; i < HeldSteps; i++)
        {
            map.Step(src);
            Assert.False(map.Fired(action), $"{action} fired while held (step {i})");
        }

        release();
        map.Step(src);
        Assert.True(map.Fired(action), $"{action} did not fire on the up-step");

        map.Step(src);
        Assert.False(map.Fired(action), $"{action} fired again after release");
    }

    [Theory]
    [MemberData(nameof(HeldKeys))]
    public void HeldKeyFiresEveryStepWhileDown(InputAction action, Key key)
    {
        var src = new FakeInputSource();
        var map = new InputMap();
        Assert.Equal(InputKind.Held, InputMap.KindOf(action));

        src.Keys.Add(key);
        for (int i = 0; i < HeldSteps; i++)
        {
            map.Step(src);
            Assert.True(map.Fired(action), $"{action} not fired on held step {i}");
        }

        src.Keys.Remove(key);
        map.Step(src);
        Assert.False(map.Fired(action));
    }

    [Fact]
    public void FireHeldOnPadA()
    {
        var src = new FakeInputSource();
        var map = new InputMap();
        src.Buttons.Add(PadButton.A);
        for (int i = 0; i < HeldSteps; i++)
        {
            map.Step(src);
            Assert.True(map.Fired(InputAction.Fire));
        }
        src.Buttons.Clear();
        map.Step(src);
        Assert.False(map.Fired(InputAction.Fire));
    }

    [Fact]
    public void StickDrivesHeldSpinAndThrust()
    {
        var src = new FakeInputSource();
        var map = new InputMap();

        src.LeftStickX = -0.8f;
        src.LeftStickY = 0.7f;
        for (int i = 0; i < HeldSteps; i++)
        {
            map.Step(src);
            Assert.True(map.Fired(InputAction.SpinLeft));
            Assert.False(map.Fired(InputAction.SpinRight));
            Assert.True(map.Fired(InputAction.Thrust));
        }

        src.LeftStickX = 0.8f;
        map.Step(src);
        Assert.True(map.Fired(InputAction.SpinRight));
        Assert.False(map.Fired(InputAction.SpinLeft));

        // Inside the deadzone / threshold nothing is held.
        src.LeftStickX = 0.2f;
        src.LeftStickY = 0.1f;
        map.Step(src);
        Assert.False(map.Fired(InputAction.SpinLeft));
        Assert.False(map.Fired(InputAction.SpinRight));
        Assert.False(map.Fired(InputAction.Thrust));
    }

    [Theory]
    [MemberData(nameof(PressKeys))]
    public void PressKeyFiresOnlyOnDownStep(InputAction action, Key key)
    {
        var src = new FakeInputSource();
        src.Keys.Add(key);
        AssertPressSequence(src, action, () => src.Keys.Remove(key));
    }

    [Theory]
    [MemberData(nameof(PressButtons))]
    public void PressButtonFiresOnlyOnDownStep(InputAction action, PadButton button)
    {
        var src = new FakeInputSource();
        src.Buttons.Add(button);
        AssertPressSequence(src, action, () => src.Buttons.Remove(button));
    }

    private static void AssertPressSequence(FakeInputSource src, InputAction action, Action release)
    {
        var map = new InputMap();
        Assert.Equal(InputKind.Press, InputMap.KindOf(action));

        map.Step(src);
        Assert.True(map.Fired(action), $"{action} did not fire on the down step");
        for (int i = 0; i < HeldSteps; i++)
        {
            map.Step(src);
            Assert.False(map.Fired(action), $"{action} fired again while held (step {i})");
        }

        release();
        map.Step(src);
        Assert.False(map.Fired(action), $"{action} fired on release");
    }

    [Fact]
    public void F1HeldAcrossStepsTogglesOnce()
    {
        var src = new FakeInputSource();
        var map = new InputMap();
        src.Keys.Add(Key.F1);

        int toggles = 0;
        for (int i = 0; i < 5; i++)
        {
            map.Step(src);
            if (map.Fired(InputAction.ToggleFullscreen)) toggles++;
        }
        Assert.Equal(1, toggles);
    }

    [Theory]
    [InlineData(Key.LeftAlt)]
    [InlineData(Key.RightAlt)]
    public void AltEnterTogglesFullscreenNotStart(Key alt)
    {
        var src = new FakeInputSource();
        var map = new InputMap();
        src.Keys.Add(alt);
        map.Step(src);
        src.Keys.Add(Key.Enter);
        map.Step(src);

        Assert.True(map.Fired(InputAction.ToggleFullscreen));
        Assert.False(map.Fired(InputAction.Start));
    }

    [Fact]
    public void EscapeAndBackMapToExit()
    {
        Assert.Equal(InputKind.Press, InputMap.KindOf(InputAction.Exit));
        var src = new FakeInputSource();
        var map = new InputMap();
        src.Keys.Add(Key.Escape);
        map.Step(src);
        Assert.True(map.Fired(InputAction.Exit));

        src.Clear();
        map.Step(src);
        src.Buttons.Add(PadButton.Back);
        map.Step(src);
        Assert.True(map.Fired(InputAction.Exit));
    }

    [Fact]
    public void KeyboardLeftRightReportOwnRelease()
    {
        var src = new FakeInputSource();
        var map = new InputMap();
        src.Keys.Add(Key.Left);
        src.Keys.Add(Key.Right);
        map.Step(src);
        map.Step(src);
        Assert.False(map.KeyLeftReleased);
        Assert.False(map.KeyRightReleased);

        src.Keys.Remove(Key.Left);
        map.Step(src);
        Assert.True(map.KeyLeftReleased);
        Assert.False(map.KeyRightReleased);

        src.Keys.Remove(Key.Right);
        map.Step(src);
        Assert.False(map.KeyLeftReleased);
        Assert.True(map.KeyRightReleased);

        map.Step(src);
        Assert.False(map.KeyRightReleased);
    }

    [Theory]
    [InlineData(0.2f, 0f)]
    [InlineData(0.3f, 0f)]
    [InlineData(-0.2f, 0f)]
    [InlineData(0.8f, 0.5f)]
    [InlineData(-0.8f, -0.5f)]
    [InlineData(1.0f, 0.7f)]
    public void StickXDeadzone(float x, float expected)
    {
        // 1e-5 tolerance: float rounding of e.g. 0.8f - 0.3f is ~1e-8.
        Assert.Equal(expected, InputMap.StickX(x), 1e-5f);
    }

    [Theory]
    [InlineData(0.1f, 0f)]
    [InlineData(0.2f, 0f)]
    [InlineData(0.7f, 0.5f)]
    [InlineData(-0.7f, 0f)]
    [InlineData(1.0f, 0.8f)]
    public void StickYThreshold(float y, float expected)
    {
        Assert.Equal(expected, InputMap.StickY(y), 1e-5f);
    }

    [Fact]
    public void StepExposesStickValues()
    {
        var src = new FakeInputSource { LeftStickX = -0.8f, LeftStickY = 0.7f };
        var map = new InputMap();
        map.Step(src);
        Assert.Equal(-0.5f, map.SpinValue, 1e-5f);
        Assert.Equal(0.5f, map.ThrustValue, 1e-5f);

        src.LeftStickX = 0.1f;
        src.LeftStickY = -0.9f;
        map.Step(src);
        Assert.Equal(0f, map.SpinValue);
        Assert.Equal(0f, map.ThrustValue);
    }

    [Fact]
    public void EveryActionHasABinding()
    {
        foreach (var a in Enum.GetValues<InputAction>())
            Assert.Contains(InputMap.Bindings, b => b.Action == a);
    }
}
