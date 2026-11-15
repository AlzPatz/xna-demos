namespace XnaDemos.Demos.Dan.Cards;

/// <summary>Card suits in the original's enum order (legacy DansCardGames DeckOfCards.cs:10-16).</summary>
public enum CardSuit
{
    Clubs,
    Diamonds,
    Spades,
    Hearts,
}

/// <summary>Card values in the original's enum order, Ace low (legacy DansCardGames DeckOfCards.cs:18-33).</summary>
public enum CardValue
{
    Ace,
    Two,
    Three,
    Four,
    Five,
    Six,
    Seven,
    Eight,
    Nine,
    Ten,
    Jack,
    Queen,
    King,
}

/// <summary>
/// One playing card: just its suit and value. Textures, positions and visibility from the original
/// Card class (DeckOfCards.cs:35-94) belong to whichever demo draws the card, so this module stays
/// reusable (PokaPlaya).
/// </summary>
public readonly record struct Card(CardSuit Suit, CardValue Value)
{
    /// <summary>"Value of Suit", e.g. "Ace of Clubs" (legacy DeckOfCards.cs:90-93).</summary>
    public override string ToString() => Value + " of " + Suit;
}
