using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Dan.Cards;
using XnaDemos.Demos.Dan.PokaPlaya.Rules;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Dan.PokaPlaya;

/// <summary>
/// Dan's PokaPlaya (a .NET 3.5 console poker game against a dealer, February 2009; legacy
/// README.md) as a card table. The rules engine in Rules/ is the 2009 code ported as it is; this
/// class replaces the blocking console loop (legacy PokaPlayaFinal/PPF.cs:803-1008) with a state
/// machine: Bet, then Flop (call or fold), then Showdown (again or quit).
///
/// Controls: digits type a bet, Left/Down -10, Right/Up +10, Enter deals; C calls, F folds; at the
/// showdown Enter or Y plays again and N quits. Every key has an on-screen button for the mouse.
///
/// Deliberate deviations, named:
/// - Dealing: each hand uses a fresh shared Cards Deck shuffled with the seeded DemoContext Random,
///   instead of the original's one static deck with a 100-swap Shuffle on a new Random() and a
///   pre-increment, wrapping DealCard (PPF.cs:89-129). Only 11 of 52 cards are dealt per hand, so
///   the shared Deck.Deal (which throws when empty) never runs out. The legacy deal order is kept:
///   player 2, board 0..4, board 5..6 on a call, then dealer 2.
/// - Bet entry: there is no Backspace key, so digits append and the arrows/buttons adjust by 10.
///   The typed bet is reset to 0 each round, as currentBet is (PPF.cs:829). Negative bets, which the
///   console accepted through Convert.ToInt32, cannot be entered.
/// - Currency is written "GBP" (the console printed a pound sign; drawn text is ASCII only).
/// </summary>
[Demo("pokaplaya", "PokaPlaya", DemoSections.DansCorner, 20, 2009,
      "Console poker against the dealer from 2009, now a card table", 1280, 720, 60,
      Controls = new[]
      {
          "0-9: type a bet",
          "Left / Down / click -10: bet 10 less",
          "Right / Up / click +10: bet 10 more",
          "Enter / click Deal: place the bet",
          "C / click Call: call",
          "F / click Fold: fold",
          "Enter / Y / click Again: next hand",
          "N / click Quit: back to launcher",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class PokaPlayaDemo : IDemo
{
    internal enum Phase
    {
        Bet,
        Flop,
        Showdown,
    }

    public const int ScreenWidth = 1280;
    public const int ScreenHeight = 720;

    /// <summary>The console's insufficient funds line (PPF.cs:847).</summary>
    public const string InsufficientFunds = "**Insufficient funds to make that bet**";

    /// <summary>Step of the arrow keys and the -10 / +10 buttons.</summary>
    public const int BetStep = 10;

    private const float CardW = CardArt.CardWidth;
    private const float CardH = CardArt.CardHeight;
    private const float CardGap = 8f;

    /// <summary>The play area left of the payout table.</summary>
    private const float TableWidth = 960f;

    private const float DealerY = 50f;
    private const float BoardY = 250f;
    private const float PlayerY = 470f;

    private static readonly Colour Felt = new(20, 100, 50, 255);
    private static readonly Colour PanelColour = new(10, 60, 30, 255);
    private static readonly Colour TextColour = Colour.White;
    private static readonly Colour HighlightColour = new(255, 230, 120, 255);
    private static readonly Colour ButtonColour = new(40, 40, 40, 255);
    private static readonly Colour SlotColour = new(255, 255, 255, 90);

    private sealed record Button(string Label, RectangleF Rect);

    private static readonly Button MinusButton = new("-10 (Left)", ButtonRect(0));
    private static readonly Button PlusButton = new("+10 (Right)", ButtonRect(1));
    private static readonly Button DealButton = new("Deal (Enter)", ButtonRect(2));
    private static readonly Button CallButton = new("Call (C)", ButtonRect(0));
    private static readonly Button FoldButton = new("Fold (F)", ButtonRect(1));
    private static readonly Button AgainButton = new("Again (Enter)", ButtonRect(0));
    private static readonly Button QuitButton = new("Quit (N)", ButtonRect(1));

    private static readonly Button[] BetButtons = { MinusButton, PlusButton, DealButton };
    private static readonly Button[] FlopButtons = { CallButton, FoldButton };
    private static readonly Button[] ShowdownButtons = { AgainButton, QuitButton };

    private static readonly Key[] DigitKeys =
    {
        Key.D0, Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9,
    };

    /// <summary>One PokerHands for the whole session, as the static getHand (PPF.cs:798).</summary>
    private readonly PokerHands _hands = new();

    /// <summary>One Betting for the whole session, as the static bettingAndBanking (PPF.cs:800).</summary>
    private readonly Betting _betting = new();

    private readonly Card[] _player = new Card[2];
    private readonly Card[] _dealer = new Card[2];

    /// <summary>Community cards (PPF.cs:812); slots 5..6 keep the previous hand's cards until the call.</summary>
    private readonly Card[] _board = new Card[7];

    private readonly Dictionary<Card, ITexture> _faces = new();
    private ITexture? _back;

    private Random _rng = new(0);
    private Deck? _deck;
    private Phase _phase;
    private int _betCtr;
    private int _typedBet;
    private bool _dealt;
    private bool _wantsExit;
    private string _playerHandText = "";
    private string _dealerHandText = "";
    private string _message = "";
    private int _playerRank = -1;
    private int _dealerRank = -1;

    public bool WantsExit => _wantsExit;

    internal Phase CurrentPhase => _phase;
    internal int Bank => _betting.bankBalance;
    internal int House => _betting.houseEarnings;
    internal int CurrentBet => _betting.currentBet;
    internal int TypedBet => _typedBet;
    internal int BetCount => _betCtr;
    internal bool EnoughMoney => _betting.enoughMoney;
    internal IReadOnlyList<Card> PlayerHand => _player;
    internal IReadOnlyList<Card> DealerHand => _dealer;
    internal IReadOnlyList<Card> Board => _board;
    internal string PlayerHandText => _playerHandText;
    internal string DealerHandText => _dealerHandText;
    internal string Message => _message;
    internal int PlayerRank => _playerRank;
    internal int DealerRank => _dealerRank;

    public void Load(DemoContext ctx)
    {
        // The seeded Random is only stored here; it is drawn from when a hand is dealt.
        _rng = ctx.Random;
        foreach (var card in CardArt.AllInFileOrder())
            _faces[card] = ctx.Textures.Get(CardArt.TexturePath(card));
        _back = ctx.Textures.Get(CardArt.BackPath);
        EnterBet();
    }

    /// <summary>Top of the console loop (PPF.cs:828-830): stake and bet count back to 0.</summary>
    private void EnterBet()
    {
        _phase = Phase.Bet;
        _betting.currentBet = 0;
        _betCtr = 0;
        _typedBet = 0;
        _dealt = false;
    }

    public void Update(float dt, InputFrame input)
    {
        if (_wantsExit) return;

        bool click = input.WasPressed(MouseButton.Left);
        var mouse = input.MousePosition;
        bool Clicked(Button b) => click && b.Rect.Contains(mouse.X, mouse.Y);

        switch (_phase)
        {
            case Phase.Bet:
                UpdateBet(input, Clicked);
                break;
            case Phase.Flop:
                if (input.WasPressed(Key.C) || Clicked(CallButton))
                    Call();
                else if (input.WasPressed(Key.F) || Clicked(FoldButton))
                    Fold();
                break;
            case Phase.Showdown:
                if (input.WasPressed(Key.Enter) || input.WasPressed(Key.Y) || Clicked(AgainButton))
                    Again();
                else if (input.WasPressed(Key.N) || Clicked(QuitButton))
                    _wantsExit = true; // Anything but Y ended the 2009 loop (PPF.cs:980-990, 1005).
                break;
        }
    }

    private void UpdateBet(InputFrame input, Func<Button, bool> clicked)
    {
        for (int d = 0; d < DigitKeys.Length; d++)
        {
            if (!input.WasPressed(DigitKeys[d])) continue;
            long next = (long)_typedBet * 10 + d;
            // Too big for an int: start again from 0, like the console's catch and clear (PPF.cs:851-855).
            _typedBet = next > int.MaxValue ? 0 : (int)next;
        }

        if (input.WasPressed(Key.Left) || input.WasPressed(Key.Down) || clicked(MinusButton))
            _typedBet = Math.Max(0, _typedBet - BetStep);
        if (input.WasPressed(Key.Right) || input.WasPressed(Key.Up) || clicked(PlusButton))
            _typedBet = (int)Math.Min(int.MaxValue, (long)_typedBet + BetStep);

        if (input.WasPressed(Key.Enter) || clicked(DealButton))
            PlaceBet();
    }

    /// <summary>The bet prompt (PPF.cs:841-849) and the deal to the flop (PPF.cs:859-892).</summary>
    private void PlaceBet()
    {
        _betting.currentBet = _typedBet;
        _betting.MakeBet();
        // Quirk (PPF.cs:843): betCtr counts the attempt even when the bank cannot cover it, so a
        // refused bet raises the multiplier of a later win.
        _betCtr++;

        if (!_betting.enoughMoney)
        {
            // Stay in Bet (PPF.cs:845-849); the console read a fresh line, so the typed bet clears.
            _message = InsufficientFunds;
            _typedBet = 0;
            return;
        }

        _message = "";
        // Deviation: a fresh shared Deck per hand, shuffled with the seeded Random (see the class summary).
        _deck = new Deck();
        _deck.Shuffle(_rng);

        for (int ctr = 0; ctr < 2; ctr++)
            _player[ctr] = _deck.Deal();
        for (int ctr = 0; ctr < 5; ctr++)
            _board[ctr] = _deck.Deal();

        // Quirk (PPF.cs:885): 7 counted cards of a 2 + 7 slot merge; board slots 5..6 are not read.
        _hands.HandRank(_player, _board, 7);
        _playerHandText = _hands.bestHandString();
        _dealerHandText = "";
        _playerRank = -1;
        _dealerRank = -1;
        _dealt = true;
        _phase = Phase.Flop;
    }

    /// <summary>The call branch (PPF.cs:900-973).</summary>
    private void Call()
    {
        // Quirk (PPF.cs:903): the call stakes currentBet again but ignores enoughMoney, so a call the
        // bank cannot cover goes ahead without taking the stake.
        _betting.MakeBet();
        _betCtr++;

        for (int ctr = 5; ctr < 7; ctr++)
            _board[ctr] = _deck!.Deal();
        _hands.HandRank(_player, _board, 9);
        _playerRank = _hands.bHBoolInt;
        _playerHandText = _hands.bestHandString();

        for (int ctr = 0; ctr < 2; ctr++)
            _dealer[ctr] = _deck!.Deal();
        _hands.HandRank(_dealer, _board, 9);
        _dealerRank = _hands.bHBoolInt;
        _dealerHandText = _hands.bestHandString();

        if (_hands.HandCompare(_player, _dealer, _board, new[] { _playerRank, _dealerRank }) == 0)
        {
            _message = "Player WINS GBP " + _betting.CollectWinnings(_playerRank, _betCtr) + "!!!";
        }
        else
        {
            _message = "Player LOOSES!!!";
            // Quirk (PPF.cs:972): the house is credited one stake, though the player staked twice.
            _betting.houseEarnings += _betting.currentBet;
        }
        _phase = Phase.Showdown;
    }

    /// <summary>
    /// The fold branch (PPF.cs:999-1003): the stake is already gone and the house earns nothing.
    /// The 2009 console treated any answer other than C as a fold; here only F (or the button) folds.
    /// </summary>
    private void Fold()
    {
        _message = "";
        RestartOrExit();
    }

    /// <summary>Y at "Again??" (PPF.cs:982-986).</summary>
    private void Again()
    {
        _message = "";
        RestartOrExit();
    }

    /// <summary>The loop test (PPF.cs:1005): play on only while the bank is above 0.</summary>
    private void RestartOrExit()
    {
        if (_betting.bankBalance <= 0)
        {
            _wantsExit = true;
            return;
        }
        EnterBet();
    }

    public void Draw(IDraw2D d)
    {
        d.Begin(Matrix3x2.Identity);
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Felt);

        // Dealer row: face down until the showdown.
        d.Text("DEALER", new Vector2(TableWidth / 2f, DealerY - 30f), TextColour, 20f, TextAlign.Centre);
        float handX = RowX(2);
        for (int i = 0; i < 2; i++)
        {
            var rect = CardRect(handX, DealerY, i);
            if (_phase == Phase.Showdown) DrawFace(d, _dealer[i], rect);
            else DrawBack(d, rect);
        }
        if (_phase == Phase.Showdown)
            d.Text(_dealerHandText, new Vector2(TableWidth / 2f, DealerY + CardH + 8f), TextColour, 20f, TextAlign.Centre);

        // Board row: the flop face up, the turn and river face down until the call.
        d.Text("BOARD", new Vector2(TableWidth / 2f, BoardY - 30f), TextColour, 20f, TextAlign.Centre);
        float boardX = RowX(7);
        for (int i = 0; i < 7; i++)
        {
            var rect = CardRect(boardX, BoardY, i);
            if (!_dealt) DrawSlot(d, rect);
            else if (i < 5 || _phase == Phase.Showdown) DrawFace(d, _board[i], rect);
            else DrawBack(d, rect);
        }

        if (_message.Length > 0)
            d.Text(_message, new Vector2(TableWidth / 2f, BoardY + CardH + 24f), HighlightColour, 28f, TextAlign.Centre);

        // Player row.
        d.Text("YOUR HAND", new Vector2(TableWidth / 2f, PlayerY - 30f), TextColour, 20f, TextAlign.Centre);
        for (int i = 0; i < 2; i++)
        {
            var rect = CardRect(handX, PlayerY, i);
            if (_dealt) DrawFace(d, _player[i], rect);
            else DrawSlot(d, rect);
        }
        if (_dealt)
            d.Text(_playerHandText, new Vector2(TableWidth / 2f, PlayerY + CardH + 8f), TextColour, 20f, TextAlign.Centre);

        // Bank, as the console's status lines (PPF.cs:837-838, 895-896).
        int shownBet = _phase == Phase.Bet ? _typedBet : _betting.currentBet;
        d.Text("Balance: GBP " + _betting.bankBalance, new Vector2(20, 16), TextColour, 20f);
        d.Text("House has earnt: GBP " + _betting.houseEarnings, new Vector2(20, 42), TextColour, 20f);
        d.Text("Bet: GBP " + shownBet, new Vector2(20, 68), TextColour, 20f);

        d.Text(Prompt(), new Vector2(20, 630), TextColour, 18f);
        foreach (var b in CurrentButtons())
        {
            d.Rect(b.Rect, ButtonColour);
            d.RectOutline(b.Rect, TextColour, 2f);
            d.Text(b.Label, new Vector2(b.Rect.X + b.Rect.Width / 2f, b.Rect.Y + 10f), TextColour, 18f, TextAlign.Centre);
        }

        DrawPayoutTable(d);
        d.End();
    }

    private string Prompt() => _phase switch
    {
        Phase.Bet => "Enter bet amount: type 0-9, Left/Right for -10/+10, Enter to deal",
        Phase.Flop => "Enter F to FOLD or C to CALL",
        _ => "Again: Enter or Y to play again, N to quit",
    };

    private Button[] CurrentButtons() => _phase switch
    {
        Phase.Bet => BetButtons,
        Phase.Flop => FlopButtons,
        _ => ShowdownButtons,
    };

    /// <summary>The CollectWinnings multipliers (PPF.cs:715-747) down the right edge.</summary>
    private static void DrawPayoutTable(IDraw2D d)
    {
        float x = TableWidth + 20f;
        d.Rect(new RectangleF(TableWidth, 0, ScreenWidth - TableWidth, ScreenHeight), PanelColour);
        d.Text("PAYOUTS", new Vector2(x, 20), HighlightColour, 24f);
        d.Text("win = stake x bets x", new Vector2(x, 52), TextColour, 16f);
        float y = 90f;
        for (int i = Betting.PayoutTable.Count - 1; i >= 0; i--)
        {
            var (name, mult) = Betting.PayoutTable[i];
            d.Text(name, new Vector2(x, y), TextColour, 18f);
            d.Text("x" + mult, new Vector2(ScreenWidth - 20f, y), TextColour, 18f, TextAlign.Right);
            y += 30f;
        }
        d.Text("High card: no win", new Vector2(x, y + 10f), TextColour, 16f);
    }

    private void DrawFace(IDraw2D d, Card card, RectangleF rect)
    {
        if (_faces.TryGetValue(card, out var tex))
            d.Sprite(tex, rect, null, Colour.White);
    }

    private void DrawBack(IDraw2D d, RectangleF rect)
    {
        if (_back != null)
            d.Sprite(_back, rect, null, Colour.White);
    }

    private static void DrawSlot(IDraw2D d, RectangleF rect) => d.RectOutline(rect, SlotColour, 2f);

    /// <summary>Left edge of a centred row of <paramref name="count"/> cards in the play area.</summary>
    private static float RowX(int count) => (TableWidth - (count * CardW + (count - 1) * CardGap)) / 2f;

    private static RectangleF CardRect(float rowX, float y, int i) =>
        new(rowX + i * (CardW + CardGap), y, CardW, CardH);

    private static RectangleF ButtonRect(int i) => new(20f + i * 180f, 660f, 160f, 44f);

    public void Unload()
    {
    }
}
