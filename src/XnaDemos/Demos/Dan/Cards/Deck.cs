namespace XnaDemos.Demos.Dan.Cards;

/// <summary>
/// A 52-card deck (legacy DansCardGames DeckOfCards.cs:96-298), holding cards only: no textures or
/// positions, so other demos (PokaPlaya) can reuse it.
/// </summary>
public sealed class Deck
{
    /// <summary>Random swaps per shuffle (legacy DeckOfCards.cs:273).</summary>
    public const int ShuffleSwaps = 1000;

    private readonly Card[] _cards;
    private int _next;

    /// <summary>The 52 cards in file order, as the original constructor leaves them (DeckOfCards.cs:101-104).</summary>
    public Deck()
    {
        _cards = CardArt.AllInFileOrder();
    }

    /// <summary>The whole deck in its current order, dealt cards included.</summary>
    public IReadOnlyList<Card> Cards => _cards;

    /// <summary>Cards not yet dealt.</summary>
    public int Remaining => _cards.Length - _next;

    public bool IsEmpty => Remaining == 0;

    /// <summary>
    /// ShuffleDeck (legacy DeckOfCards.cs:269-287): 1000 times, swap a random card with a different
    /// random card. Uses the injected (seeded) <paramref name="rng"/> instead of a new Random(), then
    /// starts dealing from the top again.
    /// </summary>
    public void Shuffle(Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        for (int i = 0; i < ShuffleSwaps; i++)
        {
            int randomNumber1 = rng.Next(_cards.Length);
            int randomNumber2 = randomNumber1;

            var tempCard = _cards[randomNumber1];

            while (randomNumber2 == randomNumber1)
                randomNumber2 = rng.Next(_cards.Length);

            _cards[randomNumber1] = _cards[randomNumber2];
            _cards[randomNumber2] = tempCard;
        }
        _next = 0;
    }

    /// <summary>
    /// The next card from the top. Deliberate deviation: the original DealCard
    /// (DeckOfCards.cs:289-296) pre-increments and wraps forever, so it never empties; here the
    /// deck deals each card once, from index 0, and then is empty.
    /// </summary>
    public Card Deal()
    {
        if (IsEmpty) throw new InvalidOperationException("The deck is empty.");
        return _cards[_next++];
    }
}
