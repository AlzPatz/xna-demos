using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Dan.Cards;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Dan.DansCardGames;

/// <summary>
/// Dan's Card Games (WP7 XNA 4.0, November 2010; legacy README.md:3): a card-table sandbox. All 52
/// faces start stacked at (0,0) on a cornflower-blue screen; press on a card to pick the topmost one
/// under the cursor, drag it (clamped to the screen), release to drop it. The picked card comes to
/// the top. Touch is mapped to the left mouse button (the framework has no touch input).
///
/// Not ported, on purpose:
/// - SetDrawOrder never clears drawOrder, so every touch appends the visible cards again
///   (legacy Game1.cs:88-103); and GetTouchedCard compares a card's ZIndex against a deck index
///   (legacy Game1.cs:115). The port keeps one clean draw-order list instead.
/// - CheckBounds snaps the card's centre to the finger (legacy Game1.cs:73-86, 146). The port keeps
///   the grab offset, so dragging by (dx,dy) moves the card by exactly (dx,dy); the clamp is the same.
/// - ShuffleDeck is never called and the back (content "53") is loaded but never drawn
///   (legacy Game1.cs:55), so neither is here.
/// </summary>
[Demo("dans-card-games", "Dan's Card Games", DemoSections.DansCorner, 10, 2010,
      "WP7 card table: drag the 52 cards around", 800, 480, 60,
      Controls = new[]
      {
          "Mouse: drag a card with the left button",
      },
      HintCorner = ScreenCorner.BottomRight)]
public sealed class DansCardGamesDemo : IDemo
{
    // The original ran at 30 Hz (legacy Game1.cs:34, 333333 ticks); the ticket fixes 60 Hz, which only
    // changes how often input is sampled.

    /// <summary>Screen size: the WP7 default backbuffer, never set by the game (legacy README.md:7).</summary>
    public const int ScreenWidth = 800;
    public const int ScreenHeight = 480;

    /// <summary>Clear colour (legacy Game1.cs:155).</summary>
    private static readonly Colour Background = Colour.CornflowerBlue;

    private readonly Dictionary<Card, ITexture> _textures = new();
    private readonly Dictionary<Card, Vector2> _positions = new();
    private readonly List<Card> _drawOrder = new();
    private Card? _held;
    private Vector2 _grabOffset;

    public bool WantsExit => false;

    /// <summary>Back to front: the last card is drawn on top.</summary>
    internal IReadOnlyList<Card> DrawOrder => _drawOrder;

    /// <summary>The card being dragged, if any.</summary>
    internal Card? Held => _held;

    internal Vector2 PositionOf(Card card) => _positions[card];

    internal void SetPosition(Card card, Vector2 position) => _positions[card] = position;

    public void Load(DemoContext ctx)
    {
        _textures.Clear();
        _positions.Clear();
        _drawOrder.Clear();
        _held = null;

        // Unshuffled deck in file order; face n goes on Deck[n-1] (legacy Game1.cs:48-56).
        var deck = new Deck();
        foreach (var card in deck.Cards)
        {
            _textures[card] = ctx.Textures.Get(CardArt.TexturePath(card));
            _positions[card] = Vector2.Zero;   // legacy DeckOfCards.cs:39-40
            _drawOrder.Add(card);              // deck order (legacy Game1.cs:58-65, 88-103)
        }
    }

    public void Update(float dt, InputFrame input)
    {
        var mouse = input.MousePosition;

        if (input.WasPressed(MouseButton.Left))
        {
            _held = TopmostAt(mouse);
            if (_held is Card picked)
            {
                _drawOrder.Remove(picked);
                _drawOrder.Add(picked);
                _grabOffset = mouse - _positions[picked];
            }
        }

        if (_held is Card card && input.IsDown(MouseButton.Left))
            _positions[card] = Clamp(mouse - _grabOffset);

        if (input.WasReleased(MouseButton.Left) || !input.IsDown(MouseButton.Left))
            _held = null;
    }

    public void Draw(IDraw2D d)
    {
        d.Rect(new RectangleF(0, 0, ScreenWidth, ScreenHeight), Background);
        foreach (var card in _drawOrder)
            d.Sprite(_textures[card], _positions[card], Colour.White);   // legacy Game1.cs:159-162
    }

    public void Unload()
    {
    }

    /// <summary>
    /// The last card in draw order whose rectangle strictly contains <paramref name="p"/>
    /// (strict inequalities as legacy Game1.cs:112-113).
    /// </summary>
    private Card? TopmostAt(Vector2 p)
    {
        for (int i = _drawOrder.Count - 1; i >= 0; i--)
        {
            var card = _drawOrder[i];
            var pos = _positions[card];
            if (p.X > pos.X && p.X < pos.X + CardArt.CardWidth
                && p.Y > pos.Y && p.Y < pos.Y + CardArt.CardHeight)
                return card;
        }
        return null;
    }

    /// <summary>Keeps the card inside the screen (legacy Game1.cs:76-84).</summary>
    private static Vector2 Clamp(Vector2 v) => new(
        Math.Clamp(v.X, 0f, ScreenWidth - CardArt.CardWidth),
        Math.Clamp(v.Y, 0f, ScreenHeight - CardArt.CardHeight));
}
