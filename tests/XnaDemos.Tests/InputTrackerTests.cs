using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

public class InputTrackerTests
{
    private static readonly Size Virtual = new(1280, 720);
    private static readonly LetterboxRect Box = Letterbox.Compute(1280, 720, 1280, 720);

    [Fact]
    public void KeyHeldThreeStepsIsPressedOnFirstOnlyAndReleasedOnFourth()
    {
        var src = new FakeInputSource();
        var tracker = new InputTracker();

        src.Keys.Add(Key.Space);
        var s1 = tracker.Step(src, Box, Virtual);
        var s2 = tracker.Step(src, Box, Virtual);
        var s3 = tracker.Step(src, Box, Virtual);
        src.Keys.Clear();
        var s4 = tracker.Step(src, Box, Virtual);
        var s5 = tracker.Step(src, Box, Virtual);

        Assert.True(s1.WasPressed(Key.Space));
        Assert.False(s2.WasPressed(Key.Space));
        Assert.False(s3.WasPressed(Key.Space));

        Assert.True(s1.IsDown(Key.Space));
        Assert.True(s2.IsDown(Key.Space));
        Assert.True(s3.IsDown(Key.Space));

        Assert.False(s1.WasReleased(Key.Space));
        Assert.False(s3.WasReleased(Key.Space));
        Assert.False(s4.IsDown(Key.Space));
        Assert.True(s4.WasReleased(Key.Space));
        Assert.False(s5.WasReleased(Key.Space));
    }

    [Fact]
    public void FramesAreSnapshots()
    {
        var src = new FakeInputSource();
        var tracker = new InputTracker();
        src.Keys.Add(Key.A);
        var s1 = tracker.Step(src, Box, Virtual);
        src.Keys.Clear();
        tracker.Step(src, Box, Virtual);
        Assert.True(s1.IsDown(Key.A));
        Assert.True(s1.WasPressed(Key.A));
    }

    [Fact]
    public void MouseAndPadButtonEdges()
    {
        var src = new FakeInputSource();
        var tracker = new InputTracker();
        src.MouseButtons.Add(MouseButton.Left);
        src.PadButtons.Add(PadButton.A);
        var s1 = tracker.Step(src, Box, Virtual);
        var s2 = tracker.Step(src, Box, Virtual);
        Assert.True(s1.WasPressed(MouseButton.Left));
        Assert.True(s1.WasPressed(PadButton.A));
        Assert.False(s2.WasPressed(MouseButton.Left));
        Assert.True(s2.IsDown(PadButton.A));
    }

    [Fact]
    public void WheelDeltaIsPerStepFromRunningTotal()
    {
        var src = new FakeInputSource { MouseWheelTotal = 5f };
        var tracker = new InputTracker();
        Assert.Equal(0f, tracker.Step(src, Box, Virtual).WheelDelta);
        src.MouseWheelTotal = 7f;
        Assert.Equal(2f, tracker.Step(src, Box, Virtual).WheelDelta);
        Assert.Equal(0f, tracker.Step(src, Box, Virtual).WheelDelta);
    }

    [Fact]
    public void MouseIsMappedToVirtualAndSticksPassThrough()
    {
        // 1280x720 window around an 800x480 demo: rect (40,0,1200,720), scale 1.5.
        var src = new FakeInputSource
        {
            MousePosition = new Vector2(640, 360),
            LeftStick = new Vector2(0.5f, 0.25f),
            RightStick = new Vector2(-1f, 1f),
            LeftTrigger = 0.75f,
            RightTrigger = 1f,
        };
        var f = new InputTracker().Step(src, Letterbox.Compute(1280, 720, 800, 480), new Size(800, 480));
        Assert.Equal(400f, f.MousePosition.X, 3);
        Assert.Equal(240f, f.MousePosition.Y, 3);
        Assert.Equal(new Vector2(0.5f, 0.25f), f.LeftStick);
        Assert.Equal(new Vector2(-1f, 1f), f.RightStick);
        Assert.Equal(0.75f, f.LeftTrigger);
        Assert.Equal(1f, f.RightTrigger);
    }
}
