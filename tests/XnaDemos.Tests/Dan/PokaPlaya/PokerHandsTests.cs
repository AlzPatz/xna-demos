using XnaDemos.Demos.Dan.Cards;
using XnaDemos.Demos.Dan.PokaPlaya.Rules;

namespace XnaDemos.Tests.Dan.PokaPlaya;

/// <summary>
/// Characterisation of the 2009 hand ranking (legacy PPF.cs:140-688): one fixed hand per category
/// the original recognises, the low-trips quirk and a HandCompare tie-break. Expected values were
/// traced by hand against the legacy code; a failure means the port drifted from PPF.cs.
/// </summary>
public class PokerHandsTests
{
    /// <summary>"AC" = Ace of Clubs; values A 2-9 T J Q K, suits C D H S.</summary>
    internal static Card C(string s)
    {
        var value = s[0] switch
        {
            'A' => CardValue.Ace,
            'T' => CardValue.Ten,
            'J' => CardValue.Jack,
            'Q' => CardValue.Queen,
            'K' => CardValue.King,
            _ => (CardValue)(s[0] - '1'),
        };
        var suit = s[1] switch
        {
            'C' => CardSuit.Clubs,
            'D' => CardSuit.Diamonds,
            'H' => CardSuit.Hearts,
            'S' => CardSuit.Spades,
            _ => throw new ArgumentException(s),
        };
        return new Card(suit, value);
    }

    internal static Card[] Cards(string list) => list.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(C).ToArray();

    [Fact]
    public void CardNotationParses()
    {
        Assert.Equal(new Card(CardSuit.Clubs, CardValue.Ace), C("AC"));
        Assert.Equal(new Card(CardSuit.Diamonds, CardValue.Two), C("2D"));
        Assert.Equal(new Card(CardSuit.Hearts, CardValue.Nine), C("9H"));
        Assert.Equal(new Card(CardSuit.Spades, CardValue.Ten), C("TS"));
        Assert.Equal(new Card(CardSuit.Clubs, CardValue.King), C("KC"));
    }

    [Theory]
    [InlineData("AC 2D", "4H 6S 7C 8D 9H JS KC", -1, "High card")]
    [InlineData("AC 2D", "4H 6S 7C 8D 9H 9S KC", 0, "A pair of Nines")]
    [InlineData("AC 2D", "4H 6S 6C 8D 9H 9S KC", 1, "Two pairs, Nines & Sixs")]
    [InlineData("AC 2D", "4H 6S 7C 9D 9H 9S KC", 2, "Three of a kind, Nines")]
    [InlineData("AC 2D", "4H 5S 6C 7D 8H JS KC", 3, "Eight high straight")]
    [InlineData("AH 2C", "4H 6D 7H 8S 9H JC KH", 4, "Ace high flush, in Hearts")]
    [InlineData("2C 2D", "4H 6S 8C TD KH KS KC", 5, "Full house, Kings over Twos")]
    [InlineData("AC 2D", "4H 6S 9C 9D 9H 9S KC", 6, "Four of a kind, Nines")]
    [InlineData("AC 2D", "5S 6S 7S 8S 9S JH KC", 7, "Nine high straight flush, in Spades")]
    // Quirk (PPF.cs:326): trips lower than the pair are missed, so 2-2-2 with K-K is two pair.
    [InlineData("2C 2D", "2H 4S 6C 8D TH KS KC", 1, "Two pairs, Kings & Twos")]
    public void ClassifiesAsTheOriginal(string hole, string board, int rank, string text)
    {
        var hands = new PokerHands();
        hands.HandRank(Cards(hole), Cards(board), 9);
        Assert.Equal(rank, hands.bHBoolInt);
        Assert.Equal(text, hands.bestHandString());
    }

    [Fact]
    public void EqualPairsTieBreakOnThePairValueInBothDirections()
    {
        var board = Cards("2H 4S 6C 7D JH QS 3C");
        var kings = Cards("KC KD");
        var nines = Cards("9C 9D");

        var hands = new PokerHands();
        hands.HandRank(kings, board, 9);
        Assert.Equal(0, hands.bHBoolInt);
        hands.HandRank(nines, board, 9);
        Assert.Equal(0, hands.bHBoolInt);

        Assert.Equal(0, new PokerHands().HandCompare(kings, nines, board, new[] { 0, 0 }));
        Assert.Equal(1, new PokerHands().HandCompare(nines, kings, board, new[] { 0, 0 }));
    }

    [Fact]
    public void HighCardTieAndLowerPlayerRankFallBackToTheDealer()
    {
        // Quirk (PPF.cs:649-652): no switch case for -1, so the fallback index Length-1 wins.
        var board = Cards("2H 4S 6C 7D JH QS 3C");
        Assert.Equal(1, new PokerHands().HandCompare(Cards("KC 9D"), Cards("8C TD"), board, new[] { -1, -1 }));
        Assert.Equal(1, new PokerHands().HandCompare(Cards("KC 9D"), Cards("8C 8D"), board, new[] { -1, 0 }));
        Assert.Equal(0, new PokerHands().HandCompare(Cards("8C 8D"), Cards("KC 9D"), board, new[] { 0, -1 }));
    }
}
