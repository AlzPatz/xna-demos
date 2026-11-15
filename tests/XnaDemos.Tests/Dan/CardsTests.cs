using XnaDemos.Demos.Dan.Cards;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Dan;

public class CardsTests
{
    [Fact]
    public void MappingIsABijectionOverAll52Cards()
    {
        var seen = new HashSet<Card>();
        for (int n = 1; n <= 52; n++)
        {
            var card = CardArt.FromNumber(n);
            Assert.Equal(n, CardArt.NumberOf(card));
            Assert.True(seen.Add(card), $"file {n} repeats {card}");
            Assert.Equal("Dan/DansCardGames/cards/" + n, CardArt.TexturePath(card));
        }

        Assert.Equal(52, seen.Count);
        foreach (var suit in Enum.GetValues<CardSuit>())
            foreach (var value in Enum.GetValues<CardValue>())
                Assert.Contains(new Card(suit, value), seen);

        Assert.Throws<ArgumentOutOfRangeException>(() => CardArt.FromNumber(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CardArt.FromNumber(53));
    }

    [Fact]
    public void PinnedCardsMatchTheManifest()
    {
        // assets/Dan/DansCardGames/MANIFEST.md table.
        Assert.Equal(new Card(CardSuit.Clubs, CardValue.Ace), CardArt.FromNumber(1));
        Assert.Equal(new Card(CardSuit.Spades, CardValue.Ace), CardArt.FromNumber(2));
        Assert.Equal(new Card(CardSuit.Diamonds, CardValue.Ace), CardArt.FromNumber(4));
        Assert.Equal(new Card(CardSuit.Clubs, CardValue.King), CardArt.FromNumber(5));
        Assert.Equal(new Card(CardSuit.Hearts, CardValue.Ten), CardArt.FromNumber(19));
        Assert.Equal(new Card(CardSuit.Diamonds, CardValue.Two), CardArt.FromNumber(52));
        Assert.Equal("Ace of Clubs", CardArt.FromNumber(1).ToString());
        Assert.Equal("Dan/DansCardGames/cards/53", CardArt.BackPath);
    }

    [Fact]
    public void AllInFileOrderHoldsFileIPlusOneAtIndexI()
    {
        var all = CardArt.AllInFileOrder();
        Assert.Equal(52, all.Length);
        for (int i = 0; i < 52; i++) Assert.Equal(i + 1, CardArt.NumberOf(all[i]));
        Assert.Equal(all, new Deck().Cards.ToArray());
    }

    [Fact]
    public void EveryCardTextureExistsInOutputAssets()
    {
        var baseDir = AppContext.BaseDirectory;
        foreach (var card in CardArt.AllInFileOrder())
        {
            var path = AssetTextures.PathFor(baseDir, CardArt.TexturePath(card));
            Assert.True(File.Exists(path), $"missing {path} for {card}");
        }
        var back = AssetTextures.PathFor(baseDir, CardArt.BackPath);
        Assert.True(File.Exists(back), $"missing {back}");

        var tex = new AssetTextures(baseDir).Get(CardArt.TexturePath(CardArt.FromNumber(1)));
        Assert.Equal(CardArt.CardWidth, tex.Width);
        Assert.Equal(CardArt.CardHeight, tex.Height);
    }

    [Fact]
    public void ShuffleIsDeterministicBySeed()
    {
        var a = new Deck();
        var b = new Deck();
        a.Shuffle(new Random(7));
        b.Shuffle(new Random(7));
        Assert.Equal(a.Cards.ToArray(), b.Cards.ToArray());
        Assert.NotEqual(CardArt.AllInFileOrder(), a.Cards.ToArray());
        Assert.Equal(52, a.Cards.Distinct().Count());
    }

    [Fact]
    public void Dealing52EmptiesTheDeck()
    {
        var deck = new Deck();
        deck.Shuffle(new Random(7));
        Assert.Equal(52, deck.Remaining);
        Assert.False(deck.IsEmpty);

        var dealt = new List<Card>();
        for (int i = 0; i < 52; i++) dealt.Add(deck.Deal());

        Assert.Equal(52, dealt.Distinct().Count());
        Assert.Equal(deck.Cards.ToArray(), dealt.ToArray());
        Assert.True(deck.IsEmpty);
        Assert.Equal(0, deck.Remaining);
        Assert.Throws<InvalidOperationException>(() => deck.Deal());

        deck.Shuffle(new Random(3));
        Assert.Equal(52, deck.Remaining);
    }
}
