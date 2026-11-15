namespace XnaDemos.Demos.Dan.PokaPlaya.Rules;

/// <summary>
/// Port of PokaPlaya's Betting class (legacy PokaPlayaFinal/PPF.cs:693-752): bank balance, the
/// current stake, the house's takings and the payout switch. Names kept as the 2009 original.
/// </summary>
public sealed class Betting
{
    /// <summary>Starting bank (PPF.cs:695).</summary>
    public int bankBalance = 1000;
    public int currentBet = 0;
    public int houseEarnings = 0;
    public int winnings = 0;
    public bool enoughMoney = true;

    /// <summary>
    /// Payout table for drawing only, from the CollectWinnings switch (PPF.cs:715-747), indexed by
    /// hand rank 0..7. A win pays currentBet * timesBet * Multiplier.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, int Multiplier)> PayoutTable = new[]
    {
        ("Pair", 2),
        ("Two pair", 3),
        ("Three of a kind", 4),
        ("Straight", 6),
        ("Flush", 9),
        ("Full house", 25),
        ("Four of a kind", 50),
        ("Straight flush", 250),
    };

    /// <summary>MakeBet (PPF.cs:702-713): takes the stake only if the bank covers it, else flags it.</summary>
    public void MakeBet()
    {
        if (currentBet <= bankBalance)
        {
            bankBalance -= currentBet;
            enoughMoney = true;
        }
        else
        {
            enoughMoney = false;
        }
    }

    /// <summary>
    /// CollectWinnings (PPF.cs:715-751): the stake is multiplied by the number of bets made
    /// (timesBet), the house is credited with it and then debited the winnings, which go to the bank.
    /// Quirk (PPF.cs:745-746): the default case leaves <see cref="winnings"/> at its previous value
    /// (the game never calls it with a rank outside 0..7: a high-card hand cannot win, see
    /// PokerHands.HandCompare).
    /// </summary>
    public int CollectWinnings(int bestHandNumber, int timesBet)
    {
        currentBet = currentBet * timesBet;
        houseEarnings += currentBet;
        switch (bestHandNumber)
        {
            case 0:
                winnings = currentBet * 2;
                break;
            case 1:
                winnings = currentBet * 3;
                break;
            case 2:
                winnings = currentBet * 4;
                break;
            case 3:
                winnings = currentBet * 6;
                break;
            case 4:
                winnings = currentBet * 9;
                break;
            case 5:
                winnings = currentBet * 25;
                break;
            case 6:
                winnings = currentBet * 50;
                break;
            case 7:
                winnings = currentBet * 250;
                break;
            default:
                break;
        }
        bankBalance += winnings;
        houseEarnings -= winnings;
        return winnings;
    }
}
