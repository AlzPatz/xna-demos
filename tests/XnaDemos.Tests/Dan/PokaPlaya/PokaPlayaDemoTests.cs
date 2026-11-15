using System.Drawing;
using System.Numerics;
using System.Text.RegularExpressions;
using XnaDemos.Demos.Dan.Cards;
using XnaDemos.Demos.Dan.PokaPlaya;
using XnaDemos.Demos.Dan.PokaPlaya.Rules;
using XnaDemos.Framework;
using Phase = XnaDemos.Demos.Dan.PokaPlaya.PokaPlayaDemo.Phase;

namespace XnaDemos.Tests.Dan.PokaPlaya;

public class PokaPlayaDemoTests
{
    private const float Dt = 1f / 60f;
    private static readonly Size Virtual = new(1280, 720);

    private static readonly Key[] Digits =
    {
        Key.D0, Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9,
    };

    /// <summary>A loaded demo driven one fixed step at a time through the real InputTracker.</summary>
    internal sealed class Driver
    {
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(1280, 720, 1280, 720);

        public Driver(int seed = 1)
        {
            Demo = new PokaPlayaDemo();
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(seed), Virtual));
        }

        public PokaPlayaDemo Demo { get; }
        public FakeInputSource Src { get; } = new();

        public void Step() => Demo.Update(Dt, _tracker.Step(Src, _box, Virtual));

        /// <summary>Holds the key for one step (a press), then releases it for one step.</summary>
        public void Tap(Key key)
        {
            Src.Keys.Add(key);
            Step();
            Src.Keys.Remove(key);
            Step();
        }

        /// <summary>Types a non-negative bet digit by digit.</summary>
        public void TypeBet(int amount)
        {
            foreach (char c in amount.ToString(System.Globalization.CultureInfo.InvariantCulture))
                Tap(Digits[c - '0']);
        }

        /// <summary>A left click at a virtual point (window = virtual at 1280x720).</summary>
        public void Click(float x, float y)
        {
            Src.MousePosition = new Vector2(x, y);
            Src.MouseButtons.Add(MouseButton.Left);
            Step();
            Src.MouseButtons.Remove(MouseButton.Left);
            Step();
        }
    }

    private static List<DrawCommand> Drawn(PokaPlayaDemo demo)
    {
        var rec = new DrawRecorder();
        demo.Draw(rec);
        return rec.Commands.ToList();
    }

    private static List<string> Texts(PokaPlayaDemo demo) =>
        Drawn(demo).OfType<TextCommand>().Select(t => t.Text).ToList();

    private static int BacksDrawn(PokaPlayaDemo demo) =>
        Drawn(demo).OfType<TrianglesCommand>().Count(t => t.Texture != null && t.Texture.Name == CardArt.BackPath);

    [Fact]
    public void RegistryFindsPokaPlayaInDansCornerAndTheCardArtExists()
    {
        var demos = DemoRegistry.Discover(typeof(PokaPlayaDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == "pokaplaya");
        Assert.Equal(typeof(PokaPlayaDemo), info.Type);
        Assert.Equal("PokaPlaya", info.Attribute.Title);
        Assert.Equal(DemoSections.DansCorner, info.Attribute.Section);
        Assert.Equal(20, info.Attribute.Order);
        Assert.Equal(2009, info.Attribute.Year);
        Assert.Equal(1280, info.Attribute.Width);
        Assert.Equal(720, info.Attribute.Height);
        Assert.Equal(60, info.Attribute.StepHz);
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
        Assert.NotNull(typeof(PokaPlayaDemo).GetConstructor(Type.EmptyTypes));
        Assert.False(new PokaPlayaDemo().WantsExit);

        var paths = CardArt.AllInFileOrder().Select(CardArt.TexturePath).Append(CardArt.BackPath).ToList();
        Assert.Equal(53, paths.Distinct().Count());
        foreach (var path in paths)
            Assert.True(File.Exists(AssetTextures.PathFor(AppContext.BaseDirectory, path)), path);
    }

    [Fact]
    public void LoadStartsInBetWithTheOriginalBank()
    {
        var d = new Driver();
        Assert.Equal(Phase.Bet, d.Demo.CurrentPhase);
        Assert.Equal(1000, d.Demo.Bank);
        Assert.Equal(0, d.Demo.House);
        Assert.Equal(0, d.Demo.CurrentBet);
        Assert.Equal(0, d.Demo.TypedBet);
        Assert.False(d.Demo.WantsExit);
    }

    [Fact]
    public void BetFlopFoldReturnsToBet()
    {
        var d = new Driver();
        d.TypeBet(10);
        Assert.Equal(10, d.Demo.TypedBet);
        d.Tap(Key.Enter);
        Assert.Equal(Phase.Flop, d.Demo.CurrentPhase);
        Assert.False(string.IsNullOrEmpty(d.Demo.PlayerHandText));

        d.Tap(Key.F);
        Assert.Equal(Phase.Bet, d.Demo.CurrentPhase);
        Assert.Equal(990, d.Demo.Bank);
        Assert.Equal(0, d.Demo.House);
        Assert.Equal(0, d.Demo.TypedBet);
        Assert.Equal(0, d.Demo.CurrentBet);
        Assert.Equal(0, d.Demo.BetCount);
    }

    [Fact]
    public void BetFlopCallShowdownEnterReturnsToBet()
    {
        var d = new Driver();
        d.TypeBet(10);
        d.Tap(Key.Enter);
        Assert.Equal(Phase.Flop, d.Demo.CurrentPhase);

        d.Tap(Key.C);
        Assert.Equal(Phase.Showdown, d.Demo.CurrentPhase);
        Assert.False(string.IsNullOrEmpty(d.Demo.DealerHandText));
        Assert.True(d.Demo.Message.StartsWith("Player WINS GBP ", StringComparison.Ordinal)
                    || d.Demo.Message == "Player LOOSES!!!", d.Demo.Message);

        d.Tap(Key.Enter);
        Assert.Equal(Phase.Bet, d.Demo.CurrentPhase);
        Assert.False(d.Demo.WantsExit);
    }

    [Fact]
    public void ShowdownNQuits()
    {
        var d = new Driver();
        d.TypeBet(10);
        d.Tap(Key.Enter);
        d.Tap(Key.C);
        d.Tap(Key.N);
        Assert.True(d.Demo.WantsExit);
    }

    [Fact]
    public void ArrowsAdjustTheTypedBetByTenNeverBelowZero()
    {
        var d = new Driver();
        d.Tap(Key.Left);
        Assert.Equal(0, d.Demo.TypedBet);
        d.Tap(Key.Right);
        d.Tap(Key.Up);
        Assert.Equal(20, d.Demo.TypedBet);
        d.Tap(Key.Down);
        Assert.Equal(10, d.Demo.TypedBet);
        d.TypeBet(5);
        Assert.Equal(105, d.Demo.TypedBet);

        // Past int.MaxValue the bet resets, as the console's catch/clear (PPF.cs:851-855).
        d.TypeBet(99999999);
        Assert.Equal(0, d.Demo.TypedBet);
    }

    [Fact]
    public void MouseButtonsAdjustAndDeal()
    {
        var d = new Driver();
        // "+10 (Right)" is button 1 and "Deal (Enter)" button 2 of the bottom row (x 20 + 180i, y 660, 160 x 44).
        d.Click(280, 682);
        Assert.Equal(10, d.Demo.TypedBet);
        d.Click(460, 682);
        Assert.Equal(Phase.Flop, d.Demo.CurrentPhase);
        Assert.Equal(990, d.Demo.Bank);
        // "Fold (F)" is button 1 in the flop.
        d.Click(280, 682);
        Assert.Equal(Phase.Bet, d.Demo.CurrentPhase);
    }

    [Fact]
    public void InsufficientFundsStaysInBetAndCountsTheAttempt()
    {
        var d = new Driver();
        d.TypeBet(2000);
        d.Tap(Key.Enter);
        Assert.Equal(Phase.Bet, d.Demo.CurrentPhase);
        Assert.False(d.Demo.EnoughMoney);
        Assert.Equal(1000, d.Demo.Bank);
        Assert.Equal(PokaPlayaDemo.InsufficientFunds, d.Demo.Message);
        // Quirk (PPF.cs:843): the failed attempt still counts.
        Assert.Equal(1, d.Demo.BetCount);

        d.TypeBet(10);
        d.Tap(Key.Enter);
        Assert.Equal(Phase.Flop, d.Demo.CurrentPhase);
        Assert.Equal(2, d.Demo.BetCount);
        Assert.Equal(990, d.Demo.Bank);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(2009)]
    [InlineData(12345)]
    public void ScriptedRoundEndsWithTheBankrollTheRulesGive(int seed)
    {
        const int bet = 10;
        var d = new Driver(seed);
        d.TypeBet(bet);
        d.Tap(Key.Enter);
        d.Tap(Key.C);
        Assert.Equal(Phase.Showdown, d.Demo.CurrentPhase);

        // Rebuild the deal: one fresh shared Deck shuffled with the same seeded Random, legacy order.
        var deck = new Deck();
        deck.Shuffle(new Random(seed));
        var player = new Card[2];
        var dealer = new Card[2];
        var board = new Card[7];
        for (int i = 0; i < 2; i++) player[i] = deck.Deal();
        for (int i = 0; i < 5; i++) board[i] = deck.Deal();

        // The same call sequence on a fresh engine (acesHighStr is sticky, so the order matters).
        var hands = new PokerHands();
        hands.HandRank(player, board, 7);
        for (int i = 5; i < 7; i++) board[i] = deck.Deal();
        hands.HandRank(player, board, 9);
        int r0 = hands.bHBoolInt;
        for (int i = 0; i < 2; i++) dealer[i] = deck.Deal();
        hands.HandRank(dealer, board, 9);
        int r1 = hands.bHBoolInt;
        int winner = hands.HandCompare(player, dealer, board, new[] { r0, r1 });

        Assert.Equal(player, d.Demo.PlayerHand.ToArray());
        Assert.Equal(board, d.Demo.Board.ToArray());
        Assert.Equal(dealer, d.Demo.DealerHand.ToArray());
        Assert.Equal(r0, d.Demo.PlayerRank);
        Assert.Equal(r1, d.Demo.DealerRank);

        // Two stakes taken; a win pays stake x betCtr (2) x the multiplier (PPF.cs:903, 967, 715-750).
        int winnings = winner == 0 ? bet * 2 * BettingTests.Multipliers[r0] : 0;
        Assert.Equal(1000 - bet - bet + winnings, d.Demo.Bank);
        // House: a win nets stake x 2 - winnings; a loss adds one stake only (PPF.cs:972).
        Assert.Equal(winner == 0 ? bet * 2 - winnings : bet, d.Demo.House);
        Assert.Equal(winner == 0 ? "Player WINS GBP " + winnings + "!!!" : "Player LOOSES!!!", d.Demo.Message);
    }

    [Fact]
    public void FiftyHandsNeverRunTheDeckOut()
    {
        var d = new Driver(seed: 5);
        for (int hand = 0; hand < 50; hand++)
        {
            d.Tap(Key.D1);
            d.Tap(Key.Enter);
            Assert.Equal(Phase.Flop, d.Demo.CurrentPhase);
            if (hand % 2 == 0)
            {
                d.Tap(Key.C);
                Assert.Equal(Phase.Showdown, d.Demo.CurrentPhase);
                d.Tap(Key.Enter);
            }
            else
            {
                d.Tap(Key.F);
            }
            Assert.Equal(Phase.Bet, d.Demo.CurrentPhase);
            Assert.False(d.Demo.WantsExit);
        }
        Assert.True(d.Demo.Bank > 0);
    }

    [Fact]
    public void EveryDrawnStringIsPrintableAsciiInEveryState()
    {
        var d = new Driver(seed: 2);
        var states = new List<(string Name, List<string> Texts, int Backs)>();

        states.Add(("bet", Texts(d.Demo), BacksDrawn(d.Demo)));

        d.TypeBet(2000);
        d.Tap(Key.Enter);
        var funds = Texts(d.Demo);
        Assert.Contains(PokaPlayaDemo.InsufficientFunds, funds);
        states.Add(("insufficient funds", funds, BacksDrawn(d.Demo)));

        d.TypeBet(10);
        d.Tap(Key.Enter);
        var flop = Texts(d.Demo);
        Assert.Contains(d.Demo.PlayerHandText, flop);
        // Dealer's two cards and the turn and river are face down.
        Assert.Equal(4, BacksDrawn(d.Demo));
        states.Add(("flop", flop, 4));

        d.Tap(Key.C);
        var showdown = Texts(d.Demo);
        Assert.Contains(d.Demo.DealerHandText, showdown);
        Assert.Contains(d.Demo.Message, showdown);
        Assert.Equal(0, BacksDrawn(d.Demo));
        states.Add(("showdown", showdown, 0));

        foreach (var (name, texts, _) in states)
        {
            Assert.Contains(texts, t => t.StartsWith("Balance: GBP ", StringComparison.Ordinal));
            Assert.Contains(texts, t => t.StartsWith("House has earnt: GBP ", StringComparison.Ordinal));
            Assert.Contains(texts, t => t.StartsWith("Bet: GBP ", StringComparison.Ordinal));
            Assert.Contains(texts, t => t == "x250");
            foreach (var text in texts)
            {
                Assert.All(text, c => Assert.InRange(c, ' ', '~'));
                // The recorder turns non-ASCII into '?', and no PokaPlaya string uses '?', so any '?' is a leak.
                Assert.False(text.Contains('?'), $"{name}: '{text}'");
            }
        }
    }

    [Fact]
    public void DemoSourceIsAsciiWithNoHostLibraryNames()
    {
        var root = HostBoundaryTests.RepoRoot();
        var dirs = new[]
        {
            Path.Combine(root, "src", "XnaDemos", "Demos", "Dan", "PokaPlaya"),
            Path.Combine(root, "tests", "XnaDemos.Tests", "Dan", "PokaPlaya"),
        };
        var files = dirs.SelectMany(dir => Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories)).ToList();
        Assert.Contains(files, f => f.EndsWith("PokaPlayaDemo.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("PokerHands.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("Betting.cs", StringComparison.Ordinal));

        var qualified = new Regex(@"\b(Yak2D|MiniAudioEx)\.[A-Za-z]");
        foreach (var f in files)
        {
            var text = File.ReadAllText(f);
            Assert.All(text, c => Assert.True(c == '\n' || c == '\r' || (c >= ' ' && c <= '~'), $"{Path.GetFileName(f)}: char {(int)c}"));
            Assert.DoesNotMatch(qualified, text);
        }
    }
}
