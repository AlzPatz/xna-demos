using GameTest;

namespace BlackHolesAndAssSteriods.Tests;

public class FixedStepClockTests
{
    [Fact]
    public void OneSixtiethGivesOneStep() => Assert.Equal(1, new FixedStepClock().Advance(1f / 60f));

    [Fact]
    public void PointOneGivesSixSteps() => Assert.Equal(6, new FixedStepClock().Advance(0.1f));

    [Fact]
    public void LongFrameIsCappedNotDropped() => Assert.Equal(6, new FixedStepClock().Advance(0.5f));

    [Fact]
    public void NaNCountsAsZero() => Assert.Equal(0, new FixedStepClock().Advance(float.NaN));

    [Fact]
    public void NegativeCountsAsZero() => Assert.Equal(0, new FixedStepClock().Advance(-1f));

    [Fact]
    public void TwoHalfStepsAccumulate()
    {
        var clock = new FixedStepClock();
        Assert.Equal(0, clock.Advance(1f / 120f));
        Assert.Equal(1, clock.Advance(1f / 120f));
    }

    [Fact]
    public void ConstantsMatchSpec()
    {
        Assert.Equal(1f / 60f, FixedStepClock.StepSeconds);
        Assert.Equal(0.1f, FixedStepClock.MaxFrameSeconds);
    }
}
