namespace XnaDemos.Demos.Dan.Cards;

/// <summary>
/// The card art numbering of assets/Dan/DansCardGames/cards/ (MANIFEST.md): file n = 4*r + s + 1,
/// with r over <see cref="FileValueOrder"/> and s over <see cref="FileSuitOrder"/>. This is the order
/// DeckOfCards' constructor leaves Deck[] in (ResetDeckValue(0,2,3,1,true), legacy DeckOfCards.cs:103),
/// and Game1 loads face n into Deck[n-1] (legacy Game1.cs:48-56). Paths only, no textures.
/// </summary>
public static class CardArt
{
    /// <summary>Card width in pixels (legacy Game1.cs:23, textureX).</summary>
    public const int CardWidth = 72;

    /// <summary>Card height in pixels (legacy Game1.cs:24, textureY).</summary>
    public const int CardHeight = 96;

    /// <summary>Number of faces; the back is the next file (legacy Game1.cs:48-55).</summary>
    public const int FaceCount = 52;

    /// <summary>Asset folder of the faces, under assets/.</summary>
    public const string Folder = "Dan/DansCardGames/cards/";

    /// <summary>The card back, content "53" (legacy Game1.cs:55).</summary>
    public const string BackPath = Folder + "53";

    /// <summary>
    /// Suit slot s: ResetDeckValue(0,2,3,1,...) puts suits 0,2,3,1 in slots 0..3
    /// (legacy DeckOfCards.cs:103, 207-224), i.e. Clubs, Spades, Hearts, Diamonds.
    /// </summary>
    public static readonly IReadOnlyList<CardSuit> FileSuitOrder = new[]
    {
        CardSuit.Clubs, CardSuit.Spades, CardSuit.Hearts, CardSuit.Diamonds,
    };

    /// <summary>
    /// Value row r: the ace-high loop runs o = 13 down to 1, with 13 meaning Ace
    /// (legacy DeckOfCards.cs:202, 225-230), i.e. Ace, King, Queen, Jack, Ten, ..., Two.
    /// </summary>
    public static readonly IReadOnlyList<CardValue> FileValueOrder = new[]
    {
        CardValue.Ace, CardValue.King, CardValue.Queen, CardValue.Jack, CardValue.Ten,
        CardValue.Nine, CardValue.Eight, CardValue.Seven, CardValue.Six, CardValue.Five,
        CardValue.Four, CardValue.Three, CardValue.Two,
    };

    /// <summary>The card shown by file n (1..52).</summary>
    public static Card FromNumber(int n)
    {
        if (n < 1 || n > FaceCount)
            throw new ArgumentOutOfRangeException(nameof(n), n, "Card faces are numbered 1..52.");
        int i = n - 1;
        return new Card(FileSuitOrder[i % 4], FileValueOrder[i / 4]);
    }

    /// <summary>The file number (1..52) of a card: 4*r + s + 1.</summary>
    public static int NumberOf(Card card)
    {
        int r = IndexOf(FileValueOrder, card.Value);
        int s = IndexOf(FileSuitOrder, card.Suit);
        if (r < 0 || s < 0)
            throw new ArgumentOutOfRangeException(nameof(card), card, "Not one of the 52 cards.");
        return 4 * r + s + 1;
    }

    /// <summary>Asset path of a face, without extension (as ITextures.Get expects).</summary>
    public static string TexturePath(Card card) => Folder + NumberOf(card);

    /// <summary>The 52 cards in file order: index i holds file i+1, as the original Deck[] after its constructor.</summary>
    public static Card[] AllInFileOrder()
    {
        var cards = new Card[FaceCount];
        for (int i = 0; i < FaceCount; i++) cards[i] = FromNumber(i + 1);
        return cards;
    }

    private static int IndexOf<T>(IReadOnlyList<T> list, T item) where T : struct, Enum
    {
        for (int i = 0; i < list.Count; i++)
            if (EqualityComparer<T>.Default.Equals(list[i], item)) return i;
        return -1;
    }
}
