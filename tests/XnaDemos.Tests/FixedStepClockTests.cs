using XnaDemos.Framework;

namespace XnaDemos.Tests;

/// <summary>BH FixedStepClockTests ported to the stepHz constructor, plus 30 Hz and stepHz 0.</summary>
public class FixedStepClockTests
{
    [Fact]
    public void OneSixtiethGivesOneStep() => Assert.Equal(1, new FixedStepClock(60).Advance(1f / 60f));

    [Fact]
    public void PointOneGivesSixSteps() => Assert.Equal(6, new FixedStepClock(60).Advance(0.1f));

    [Fact]
    public void LongFrameIsCappedNotDropped() => Assert.Equal(6, new FixedStepClock(60).Advance(0.5f));

    [Fact]
    public void NaNCountsAsZero() => Assert.Equal(0, new FixedStepClock(60).Advance(float.NaN));

    [Fact]
    public void NegativeCountsAsZero() => Assert.Equal(0, new FixedStepClock(60).Advance(-1f));

    [Fact]
    public void TwoHalfStepsAccumulate()
    {
        var clock = new FixedStepClock(60);
        Assert.Equal(0, clock.Advance(1f / 120f));
        Assert.Equal(1, clock.Advance(1f / 120f));
    }

    [Fact]
    public void ConstantsMatchSpec()
    {
        Assert.Equal(1f / 60f, new FixedStepClock(60).StepSeconds);
        Assert.Equal(0.1f, FixedStepClock.MaxFrameSeconds);
    }

    [Fact]
    public void ThirtyHzStepIsOneThirtieth()
    {
        var clock = new FixedStepClock(30);
        Assert.Equal(1f / 30f, clock.StepSeconds);
        Assert.Equal(1, clock.Advance(1f / 30f));
    }

    [Fact]
    public void ThirtyHzPointOneGivesThreeSteps() => Assert.Equal(3, new FixedStepClock(30).Advance(0.1f));

    [Fact]
    public void ThirtyHzLongFrameIsCapped() => Assert.Equal(3, new FixedStepClock(30).Advance(0.5f));

    [Fact]
    public void ThirtyHzTwoSixtiethsMakeOneStep()
    {
        var clock = new FixedStepClock(30);
        Assert.Equal(0, clock.Advance(1f / 60f));
        Assert.Equal(1, clock.Advance(1f / 60f));
    }

    [Fact]
    public void VariableGivesOneStepPerFrameWithFrameDt()
    {
        var clock = new FixedStepClock(0);
        Assert.True(clock.IsVariable);
        Assert.Equal(1, clock.Advance(0.02f));
        Assert.Equal(0.02f, clock.StepSeconds);
        Assert.Equal(1, clock.Advance(0.005f));
        Assert.Equal(0.005f, clock.StepSeconds);
    }

    [Fact]
    public void VariableClampsDtToPointOne()
    {
        var clock = new FixedStepClock(0);
        Assert.Equal(1, clock.Advance(0.5f));
        Assert.Equal(0.1f, clock.StepSeconds);
    }

    [Fact]
    public void VariableZeroNaNOrNegativeFrameRunsNothing()
    {
        var clock = new FixedStepClock(0);
        Assert.Equal(0, clock.Advance(0f));
        Assert.Equal(0, clock.Advance(float.NaN));
        Assert.Equal(0, clock.Advance(-1f));
    }

    [Fact]
    public void NegativeStepHzThrows() => Assert.Throws<ArgumentOutOfRangeException>(() => new FixedStepClock(-1));
}
