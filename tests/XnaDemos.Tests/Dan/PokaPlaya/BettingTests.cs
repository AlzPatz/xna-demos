using XnaDemos.Demos.Dan.PokaPlaya;
using XnaDemos.Demos.Dan.PokaPlaya.Rules;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Dan.PokaPlaya;

/// <summary>The 2009 bank and payout rules (legacy PPF.cs:693-752).</summary>
public class BettingTests
{
    /// <summary>The CollectWinnings switch multipliers by rank 0..7 (PPF.cs:719-747).</summary>
    internal static readonly int[] Multipliers = { 2, 3, 4, 6, 9, 25, 50, 250 };

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void WinPaysStakeTimesBetsTimesTheCategoryMultiplier(int category)
    {
        var betting = new Betting { currentBet = 10 };
        int before = betting.bankBalance;

        int won = betting.CollectWinnings(category, 2);

        Assert.Equal(20 * Multipliers[category], won);
        Assert.Equal(before + won, betting.bankBalance);
        Assert.Equal(20, betting.currentBet);
        Assert.Equal(20 - won, betting.houseEarnings);
        Assert.Equal(Multipliers[category], Betting.PayoutTable[category].Multiplier);
    }

    [Fact]
    public void ABetTakesExactlyTheStake()
    {
        var betting = new Betting { currentBet = 10 };
        betting.MakeBet();
        Assert.True(betting.enoughMoney);
        Assert.Equal(990, betting.bankBalance);
        Assert.Equal(0, betting.houseEarnings);
    }

    [Fact]
    public void ABetAboveTheBalanceIsRefusedAndTakesNothing()
    {
        var betting = new Betting { currentBet = 2000 };
        betting.MakeBet();
        Assert.False(betting.enoughMoney);
        Assert.Equal(1000, betting.bankBalance);
    }

    [Fact]
    public void FoldThroughTheDemoLosesOnlyTheSingleBet()
    {
        var d = new PokaPlayaDemoTests.Driver(seed: 3);
        d.TypeBet(10);
        d.Tap(Key.Enter);
        Assert.Equal(PokaPlayaDemo.Phase.Flop, d.Demo.CurrentPhase);
        Assert.Equal(990, d.Demo.Bank);

        d.Tap(Key.F);
        Assert.Equal(PokaPlayaDemo.Phase.Bet, d.Demo.CurrentPhase);
        Assert.Equal(990, d.Demo.Bank);
        Assert.Equal(0, d.Demo.House);
        Assert.False(d.Demo.WantsExit);
    }
}
