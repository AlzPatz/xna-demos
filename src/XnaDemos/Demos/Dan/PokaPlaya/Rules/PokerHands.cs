using XnaDemos.Demos.Dan.Cards;

namespace XnaDemos.Demos.Dan.PokaPlaya.Rules;

/// <summary>
/// Line-for-line port of PokaPlaya's PokerHands (legacy PokaPlayaFinal/PPF.cs:140-688) onto the
/// shared <see cref="Card"/> struct. Member names and structure are kept as the 2009 original
/// (lower-case names included) so each line can be traced back. The 2009 rules are kept as they
/// are: every quirk below is commented with its PPF.cs line and NOT fixed.
///
/// Mapping onto the shared Cards module:
/// - CardValue has the same order as the original (Ace=0 .. King=12), so the value arithmetic of
///   StraightCheck and the comparisons of HandCompare carry over unchanged.
/// - CardSuit order differs: Cards has Spades=2, Hearts=3; the original had Hearts=2, Spades=3
///   (PPF.cs:12-15). That cannot change an outcome: suits are only compared for equality, counted
///   per suit in FlushCheck (with at most 9 cards only one suit can reach 5) and printed by name.
///   FlushCheck keeps the original's counter slots by name (see <see cref="LegacySuitOrder"/>).
/// - The original shared CardObject references; nothing ever mutated a card after the deck was
///   built, so copying struct values gives the same results. Arrays are still passed by reference,
///   so the in-place sorts and the StraightFlushCheck aliasing (winningCards checked as its own
///   input) behave as in 2009.
/// </summary>
public sealed class PokerHands
{
    /// <summary>
    /// FlushCheck's counter slots by name, as the original's switch (PPF.cs:416-432) and its
    /// (CardSuit)ctr cast (PPF.cs:445) with the 2009 enum order Clubs, Diamonds, Hearts, Spades.
    /// </summary>
    private static readonly CardSuit[] LegacySuitOrder =
    {
        CardSuit.Clubs, CardSuit.Diamonds, CardSuit.Hearts, CardSuit.Spades,
    };

    /// <summary>
    /// Best possible hand flags (PPF.cs:143-153): 0 pair, 1 two pair, 2 three of a kind,
    /// 3 straight, 4 flush, 5 full house, 6 four of a kind, 7 straight flush.
    /// </summary>
    public bool[] bestHandBool = new bool[8];

    /// <summary>Highest set flag of <see cref="bestHandBool"/>, -1 for high card (PPF.cs:156, 250-260).</summary>
    public int bHBoolInt;

    /// <summary>The winning cards and how many are in use (PPF.cs:159-160).</summary>
    public Card[] winningCards = Array.Empty<Card>();
    public int winningCardCtr;

    /// <summary>Whether an Ace counts high when sorting (PPF.cs:163).</summary>
    public bool acesHigh;

    /// <summary>
    /// Ace-high straight flag (PPF.cs:164). Quirk (PPF.cs:163, 383-397): HandRank never resets it;
    /// only StraightCheck's King branch writes it, so it carries over between hands (and between
    /// the HandRank calls inside HandCompare).
    /// </summary>
    public bool acesHighStr;

    /// <summary>
    /// HandRank (PPF.cs:172-268): merges the player's cards and the community cards, sorts the first
    /// <paramref name="noOfDealtCards"/> ace-low, runs the checks and sets <see cref="bHBoolInt"/>.
    /// Quirk (PPF.cs:885): at the flop the game passes 7 for a 2 + 7 slot merge, so the last two board
    /// slots (stale from the previous hand in 2009, default or stale cards here) sit past the
    /// counted range and are never read.
    /// </summary>
    public void HandRank(Card[] playersHand, Card[] communityCards, int noOfDealtCards)
    {
        // Merge the two card arrays (PPF.cs:176-178).
        Card[] cardsOnTable = new Card[playersHand.Length + communityCards.Length];
        playersHand.CopyTo(cardsOnTable, 0);
        communityCards.CopyTo(cardsOnTable, playersHand.Length);

        // Set bools for each possible hand type (PPF.cs:186-190).
        bestHandBool = new bool[8];
        for (int ctr = 0; ctr < 8; ctr++)
        {
            bestHandBool[ctr] = false;
        }

        // Placeholder winning cards are Five of Clubs (PPF.cs:194-200).
        winningCards = new Card[noOfDealtCards];
        for (int ctr = 0; ctr < noOfDealtCards; ctr++)
        {
            winningCards[ctr] = new Card(CardSuit.Clubs, CardValue.Five);
        }
        winningCardCtr = 0;

        // Aces low while sorting the dealt cards (PPF.cs:205-206).
        acesHigh = false;
        cardsOnTable = this.CardSort(cardsOnTable, noOfDealtCards, acesHigh);

        // Pair (PPF.cs:212).
        this.PairCheck(cardsOnTable, noOfDealtCards);

        // If a pair was made check two pair and threes (PPF.cs:215-219).
        if (bestHandBool[0])
        {
            this.TwoPairCheck(cardsOnTable, noOfDealtCards);
            this.ThreeKindCheck(cardsOnTable, noOfDealtCards);
        }

        // Two pair and threes means full house (PPF.cs:222-225).
        if (bestHandBool[1] && bestHandBool[2])
        {
            this.FullHouseCheck();
        }

        // Threes, then fours (PPF.cs:228-231).
        if (bestHandBool[2])
        {
            this.FourKindCheck(cardsOnTable, noOfDealtCards);
        }

        // Five or more cards: straight and flush (PPF.cs:234-238).
        if (noOfDealtCards > 4)
        {
            this.StraightCheck(cardsOnTable, noOfDealtCards);
            this.FlushCheck(cardsOnTable, noOfDealtCards);
        }

        // Straight and flush: straight flush check (PPF.cs:241-244).
        if (bestHandBool[3] && bestHandBool[4])
        {
            this.StraightFlushCheck();
        }

        acesHigh = false;

        // Flags to an int (PPF.cs:250-260).
        bHBoolInt = -1;
        for (int ctr = 0; ctr < 8; ctr++)
        {
            if (bestHandBool[ctr])
            {
                if (ctr > bHBoolInt)
                {
                    bHBoolInt = ctr;
                }
            }
        }

        // Two pair, flush or an ace-high straight sort aces high (PPF.cs:263-264). acesHighStr is the
        // sticky flag above, so a previous hand's ace-high straight still counts here.
        if (bHBoolInt == 1 || bHBoolInt == 4 || acesHighStr)
            acesHigh = true;

        // Sort the winning cards (PPF.cs:267).
        this.winningCards = this.CardSort(this.winningCards, this.winningCardCtr, acesHigh);
    }

    /// <summary>
    /// PAIR CHECK (PPF.cs:276-292): every matching pair overwrites winning cards 0 and 1, so the last
    /// pair in sorted (ace-low) order wins.
    /// </summary>
    public void PairCheck(Card[] pairChkCards, int numPairCards)
    {
        for (int ctr = 0; ctr < numPairCards - 1; ctr++)
        {
            for (int ctr2 = ctr + 1; ctr2 < numPairCards; ctr2++)
            {
                if (pairChkCards[ctr].Value == pairChkCards[ctr2].Value)
                {
                    winningCards[0] = pairChkCards[ctr];
                    winningCards[1] = pairChkCards[ctr2];
                    winningCardCtr = 2;
                    bestHandBool[0] = true;
                }
            }
        }
    }

    /// <summary>TWO PAIR CHECK (PPF.cs:297-315): a pair of another value goes to winning cards 2 and 3.</summary>
    public void TwoPairCheck(Card[] twopairChkCards, int numTwopairCards)
    {
        for (int ctr = 0; ctr < numTwopairCards - 1; ctr++)
        {
            for (int ctr2 = ctr + 1; ctr2 < numTwopairCards; ctr2++)
            {
                if (twopairChkCards[ctr].Value != winningCards[0].Value && twopairChkCards[ctr].Value != winningCards[1].Value && twopairChkCards[ctr2].Value != winningCards[0].Value && twopairChkCards[ctr2].Value != winningCards[1].Value)
                {
                    if (twopairChkCards[ctr].Value == twopairChkCards[ctr2].Value)
                    {
                        winningCards[2] = twopairChkCards[ctr];
                        winningCards[3] = twopairChkCards[ctr2];
                        winningCardCtr = 4;
                        bestHandBool[1] = true;
                    }
                }
            }
        }
    }

    /// <summary>
    /// THREE KIND CHECK (PPF.cs:322-345). Quirk (PPF.cs:326): only the value of winning cards 0/1
    /// (the highest pair) is looked for, so trips lower than a pair are missed: 2-2-2-K-K ranks as two
    /// pair. Quirk (PPF.cs:330-339): the 4 test runs before the 2 test, and a fourth matching card
    /// with winningCardCtr 3 is not stored.
    /// </summary>
    public void ThreeKindCheck(Card[] threekindChkCards, int numThreeKindCards)
    {
        for (int ctr = 0; ctr < numThreeKindCards; ctr++)
        {
            if (threekindChkCards[ctr].Value == winningCards[0].Value && threekindChkCards[ctr].Value == winningCards[1].Value)
            {
                if (threekindChkCards[ctr].Suit != winningCards[0].Suit && threekindChkCards[ctr].Suit != winningCards[1].Suit)
                {
                    if (winningCardCtr == 4)
                    {
                        winningCards[4] = threekindChkCards[ctr];
                        winningCardCtr = 5;
                    }
                    if (winningCardCtr == 2)
                    {
                        winningCards[2] = threekindChkCards[ctr];
                        winningCardCtr = 3;
                    }

                    bestHandBool[2] = true;
                }
            }
        }
    }

    /// <summary>
    /// STRAIGHT CHECK (PPF.cs:350-400). Quirk (PPF.cs:356-380): a straight is only found when a window
    /// of 5 consecutive sorted cards rises by exactly 1 each, so a pair inside the run (5-6-6-7-8-9)
    /// hides it. Quirk (PPF.cs:383-397): the Ace-high branch only runs when the window ends on a King,
    /// and it is the only writer of the sticky <see cref="acesHighStr"/>.
    /// </summary>
    public bool StraightCheck(Card[] strChkCards, int numStrCards)
    {
        bool strChk = false;
        int arrayTrim = 7 - numStrCards;
        bool check = false;

        for (int ctr = 0; ctr < 3 - arrayTrim; ctr++)
        {
            check = true;
            for (int ctr2 = 1; ctr2 < 5; ctr2++)
            {
                if (!((strChkCards[4 + ctr].Value - strChkCards[4 + ctr - ctr2].Value) == ctr2))
                {
                    check = false;
                }
                else
                {
                    if (ctr2 == 4 && check)
                    {
                        bestHandBool[3] = true;
                        winningCardCtr = 5;
                        for (int ctr3 = 0; ctr3 < winningCardCtr; ctr3++)
                        {
                            this.winningCards[ctr3] = strChkCards[ctr + ctr3];
                        }
                    }
                }
            }
            if (check)
                strChk = true;
        }

        // If the King is the highest card see if there is an Ace (PPF.cs:383-398).
        if (winningCards[4].Value == CardValue.King && strChk)
        {
            this.acesHighStr = false;
            for (int ctr3 = 0; ctr3 < numStrCards; ctr3++)
            {
                if (strChkCards[ctr3].Value == CardValue.Ace)
                {
                    for (int ctr4 = 0; ctr4 < winningCardCtr - 1; ctr4++)
                    {
                        winningCards[ctr4] = winningCards[ctr4 + 1];
                    }
                    winningCards[4] = strChkCards[ctr3];
                    this.acesHighStr = true;
                }
            }
        }
        return strChk;
    }

    /// <summary>
    /// FLUSH CHECK (PPF.cs:407-467). Quirk (PPF.cs:437-466): it sorts the winning cards before it
    /// writes the suited cards into them, sorts again when more than 5 are suited, and then shifts
    /// left numFlshCards - suitCtr times over the previous winningCardCtr, rather than keeping the
    /// top 5 suited cards.
    /// </summary>
    public void FlushCheck(Card[] flshChkCards, int numFlshCards)
    {
        int[] suitCtr = new int[4];
        for (int ctr = 0; ctr < 4; ctr++)
        {
            suitCtr[ctr] = 0;
        }
        for (int ctr = 0; ctr < numFlshCards; ctr++)
        {
            // Counter slots by name, as the original's switch (PPF.cs:416-432).
            switch (flshChkCards[ctr].Suit)
            {
                case CardSuit.Clubs:
                    suitCtr[0] += 1;
                    break;
                case CardSuit.Diamonds:
                    suitCtr[1] += 1;
                    break;
                case CardSuit.Hearts:
                    suitCtr[2] += 1;
                    break;
                case CardSuit.Spades:
                    suitCtr[3] += 1;
                    break;
                default:
                    break;
            }
        }

        int ctr3 = 0;

        for (int ctr = 0; ctr < 4; ctr++)
        {
            if (suitCtr[ctr] > 4)
            {
                acesHigh = true;
                CardSort(winningCards, suitCtr[ctr], acesHigh);
                for (int ctr2 = 0; ctr2 < numFlshCards; ctr2++)
                {
                    // The original's (CardSuit)ctr (PPF.cs:445), by name; see LegacySuitOrder.
                    if (flshChkCards[ctr2].Suit == LegacySuitOrder[ctr])
                    {
                        winningCards[ctr3] = flshChkCards[ctr2];
                        ctr3++;
                    }
                }
                if (suitCtr[ctr] > 5)
                {
                    acesHigh = true;
                    CardSort(winningCards, suitCtr[ctr], acesHigh);
                    for (int ctr4 = 0; ctr4 < numFlshCards - suitCtr[ctr]; ctr4++)
                    {
                        for (int ctr5 = 0; ctr5 < winningCardCtr; ctr5++)
                        {
                            winningCards[ctr5] = winningCards[ctr5 + 1];
                        }
                    }
                }
                bestHandBool[4] = true;
                winningCardCtr = 5;
            }
        }
    }

    /// <summary>
    /// FULL HOUSE CHECK (PPF.cs:473-477). Quirk: a full house is just the two-pair and trips flags
    /// (PPF.cs:222) plus 5 winning cards in use; it never checks the cards themselves.
    /// </summary>
    public void FullHouseCheck()
    {
        if (winningCardCtr == 5)
            bestHandBool[5] = true;
    }

    /// <summary>FOUR KIND CHECK (PPF.cs:483-501): a fourth card matching winning cards 0-2 in value, of a new suit.</summary>
    public void FourKindCheck(Card[] fourkindCheckCards, int numFourkindCards)
    {
        for (int ctr = 0; ctr < numFourkindCards - 1; ctr++)
        {
            for (int ctr2 = ctr + 1; ctr2 < numFourkindCards; ctr2++)
            {
                if (fourkindCheckCards[ctr].Value == winningCards[0].Value && fourkindCheckCards[ctr].Value == winningCards[1].Value && fourkindCheckCards[ctr].Value == winningCards[2].Value)
                {
                    if (fourkindCheckCards[ctr].Suit != winningCards[0].Suit && fourkindCheckCards[ctr].Suit != winningCards[1].Suit && fourkindCheckCards[ctr].Suit != winningCards[2].Suit)
                    {
                        winningCards[3] = fourkindCheckCards[ctr];
                        winningCardCtr = 4;
                        bestHandBool[6] = true;
                    }
                }
            }
        }
    }

    /// <summary>
    /// STRAIGHT FLUSH CHECK (PPF.cs:507-511): runs StraightCheck over the winning (flush) cards, with
    /// the winning cards array as its own input, as the original does.
    /// </summary>
    public void StraightFlushCheck()
    {
        if (StraightCheck(winningCards, winningCardCtr))
            bestHandBool[7] = true;
    }

    /// <summary>
    /// CARD SORTER (PPF.cs:517-562): bubble sort ascending (ace low) over the first
    /// <paramref name="noOfCards"/>, in place, then with <paramref name="aHigh"/> rotates leading Aces
    /// to the end. Returns the same array.
    /// </summary>
    public Card[] CardSort(Card[] cardArray, int noOfCards, bool aHigh)
    {
        bool startagain = false;
        Card buffCard1;
        Card buffCard2;
        noOfCards -= 1;

        do
        {
            startagain = false;

            for (int ctr = 0; ctr < noOfCards; ctr++)
            {
                if (cardArray[ctr].Value <= cardArray[ctr + 1].Value)
                {
                }
                else
                {
                    buffCard1 = cardArray[ctr];
                    buffCard2 = cardArray[ctr + 1];
                    cardArray[ctr] = buffCard2;
                    cardArray[ctr + 1] = buffCard1;

                    startagain = true;
                }
            }
        }
        while (startagain);
        if (aHigh)
        {
            for (int ctr = 0; ctr < noOfCards; ctr++)
            {
                if (cardArray[0].Value == CardValue.Ace)
                {
                    buffCard1 = cardArray[0];
                    for (int ctr2 = 0; ctr2 < noOfCards; ctr2++)
                    {
                        buffCard2 = cardArray[ctr2 + 1];
                        cardArray[ctr2] = buffCard2;
                    }
                    cardArray[noOfCards] = buffCard1;
                }
            }
        }
        return (cardArray);
    }

    /// <summary>
    /// HAND COMPARISON (PPF.cs:569-655): returns the index into <paramref name="winningPlayerNumber"/>
    /// of the winner (0 = the player, 1 = the dealer in this game). Re-runs HandRank for each hand, so
    /// it overwrites <see cref="bHBoolInt"/>, <see cref="winningCards"/> and may set the sticky
    /// <see cref="acesHighStr"/>. Quirks, all kept:
    /// - PPF.cs:649-652: with no winner it falls back to index Length-1, the dealer, so a high-card tie
    ///   (-1 vs -1, no switch case) and any hand where the player's rank is lower go to the dealer.
    /// - PPF.cs:591: at equal pair, trips or quads the player wins when their card is equal or an Ace.
    /// - PPF.cs:619-622: in the two-pair / full-house branch the else of the equality test overrides an
    ///   earlier win whenever the compared cards differ.
    /// - PPF.cs:628-630: straights and flushes compare winningCards[winningCardCtr], the 6th entry
    ///   (a Five of Clubs placeholder or a leftover card), not the top card.
    /// </summary>
    public int HandCompare(Card[] hand1, Card[] hand2, Card[] publicHand, int[] winningPlayerNumber)
    {
        int winningPlayer = -1;
        Card[] tempCards = new Card[4];

        for (int ctr = 0; ctr < winningPlayerNumber.Length - 1; ctr++)
        {
            for (int ctr2 = ctr + 1; ctr2 < winningPlayerNumber.Length; ctr2++)
            {
                if (winningPlayerNumber[ctr] >= winningPlayerNumber[ctr2])
                {
                    if (winningPlayerNumber[ctr] == winningPlayerNumber[ctr2])
                    {
                        switch (winningPlayerNumber[ctr])
                        {
                            case 0:
                            case 2:
                            case 6:
                                HandRank(hand1, publicHand, (hand1.Length + publicHand.Length));
                                tempCards[0] = winningCards[0];
                                HandRank(hand2, publicHand, (hand2.Length + publicHand.Length));
                                tempCards[1] = winningCards[0];
                                // Quirk (PPF.cs:591): equal cards, or an Ace for hand1, go to hand1.
                                if (tempCards[0].Value == CardValue.Ace || tempCards[0].Value > tempCards[1].Value || tempCards[0].Value == tempCards[1].Value)
                                {
                                    winningPlayer = ctr;
                                }
                                else
                                {
                                    winningPlayer = ctr2;
                                }
                                break;
                            case 1:
                            case 5:
                                HandRank(hand1, publicHand, (hand1.Length + publicHand.Length));
                                tempCards[0] = winningCards[0];
                                tempCards[1] = winningCards[2];
                                HandRank(hand2, publicHand, (hand2.Length + publicHand.Length));
                                tempCards[2] = winningCards[0];
                                tempCards[3] = winningCards[2];
                                if ((tempCards[1].Value > tempCards[3].Value) || (tempCards[1].Value == CardValue.Ace && tempCards[3].Value != CardValue.Ace))
                                {
                                    winningPlayer = ctr;
                                }
                                if (tempCards[1].Value == tempCards[3].Value)
                                {
                                    if ((tempCards[0].Value > tempCards[2].Value) || tempCards[0].Value == tempCards[2].Value || tempCards[0].Value == tempCards[1].Value || (tempCards[0].Value == CardValue.Ace && tempCards[2].Value != CardValue.Ace))
                                    {
                                        winningPlayer = ctr;
                                    }
                                }
                                else
                                {
                                    // Quirk (PPF.cs:619-622): overrides the win set just above
                                    // whenever the compared cards differ.
                                    winningPlayer = ctr2;
                                }
                                break;
                            case 3:
                            case 4:
                            case 7:
                                // Quirk (PPF.cs:628-630): index winningCardCtr is one past the hand.
                                HandRank(hand1, publicHand, (hand1.Length + publicHand.Length));
                                tempCards[0] = winningCards[winningCardCtr];
                                HandRank(hand2, publicHand, (hand2.Length + publicHand.Length));
                                tempCards[1] = winningCards[winningCardCtr];
                                if (tempCards[0].Value == CardValue.Ace || tempCards[0].Value > tempCards[1].Value || tempCards[0].Value == tempCards[1].Value)
                                {
                                    winningPlayer = ctr;
                                }
                                else
                                {
                                    winningPlayer = ctr2;
                                }
                                break;
                        }
                    }
                    else
                    {
                        winningPlayer = ctr;
                    }
                }
            }
        }
        // Quirk (PPF.cs:649-652): the fallback is the last index, the dealer.
        if (winningPlayer == -1)
        {
            winningPlayer = winningPlayerNumber.Length - 1;
        }

        return winningPlayer;
    }

    /// <summary>
    /// WINNING HAND STRINGS (PPF.cs:662-685). Quirk (PPF.cs:667-681): plurals just add "s" to the
    /// enum name ("Sixs"), and two pair names winning card 2 first.
    /// </summary>
    public string bestHandString()
    {
        switch (bHBoolInt)
        {
            case 0:
                return string.Format("A pair of {0}s", this.winningCards[0].Value);
            case 1:
                return string.Format("Two pairs, {0}s & {1}s", this.winningCards[2].Value, this.winningCards[0].Value);
            case 2:
                return string.Format("Three of a kind, {0}s", this.winningCards[0].Value);
            case 3:
                return string.Format("{0} high straight", this.winningCards[4].Value);
            case 4:
                return string.Format("{0} high flush, in {1}", this.winningCards[4].Value, this.winningCards[0].Suit);
            case 5:
                return string.Format("Full house, {0}s over {1}s", this.winningCards[2].Value, this.winningCards[0].Value);
            case 6:
                return string.Format("Four of a kind, {0}s", this.winningCards[0].Value);
            case 7:
                return string.Format("{0} high straight flush, in {1}", this.winningCards[4].Value, this.winningCards[4].Suit);
            default:
                return string.Format("High card");
        }
    }
}
