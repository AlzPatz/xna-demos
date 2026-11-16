using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Dan.Snake;

/// <summary>
/// Dan's Snake (WinForms, February 2009; legacy README.md:3), finished in 2026. A 20x20 grid of
/// 30x30 cells (600x600, assets/Dan/Snake/MANIFEST.md:3); the snake steps one cell every 400 ms
/// (the original's timer), steering is relative to the heading (A / Left arrow turns left, D / Right
/// arrow turns right, as the original's 'a' and 'd', legacy Form1.cs:403-472) and it wraps at the
/// edges. Head, body, corner and tail sprites are drawn rotated to the way they move.
///
/// Finished in 2026 (not in the original): an apple on a random free cell (the seeded Random from
/// DemoContext), eating it grows the snake by one and scores a point, running into yourself is game
/// over, Enter starts again at the original's starting length.
///
/// Not ported, on purpose:
/// - The PictureBox grid shuffle that moved images between cells and mutated them with RotateFlip;
///   the port keeps a list of cells and draws each sprite rotated.
/// - The turnPoints bookkeeping for corners; corners are worked out from neighbouring cells.
/// - Form2 (a sprite preview window) and the unused draft sprites snakeStart1/snakeStart2.
/// - Applying every key press at once (two turns in one tick); the port keeps one pending turn per
///   step, the latest press wins, so the snake can never reverse onto itself.
/// </summary>
[Demo("snake", "Snake", DemoSections.DansCorner, 30, 2009,
      "WinForms snake from 2009, finished in 2026", 600, 600, 60,
      Controls = new[]
      {
          "Left / A: turn left",
          "Right / D: turn right",
          "Enter (game over): play again",
      },
      HintCorner = ScreenCorner.TopRight)]
public sealed class SnakeDemo : IDemo
{
    /// <summary>The original's directions in order (legacy Form1.cs:197): 0 left, 1 up, 2 right, 3 down.</summary>
    internal enum Heading
    {
        Left,
        Up,
        Right,
        Down,
    }

    private enum Turn
    {
        None,
        Left,
        Right,
    }

    public const int Grid = 20;
    public const int Cell = 30;
    public const int ScreenSize = Grid * Cell;
    public const int StepMs = 400;
    /// <summary>
    /// Start length 5, the original's: legacy Form1.cs:50-62 builds the start in the constructor as
    /// the head, three EatApple() calls (Form1.cs:386-398, each adds one segment at x-1), then the
    /// tail, so head + three body + tail = 5 cells.
    /// </summary>
    public const int StartLength = 5;
    public const string Credit2026 = "Apples, growth and game over added in 2026";

    /// <summary>The WinForms control grey (#F0F0F0) the PictureBoxes showed through.</summary>
    private static readonly Colour Background = new(240, 240, 240, 255);
    private static readonly Colour TextColour = new(40, 40, 40, 255);

    private readonly List<(int X, int Y)> _cells = new();
    private Heading _heading;
    private Turn _pending;
    private (int X, int Y)? _apple;
    private int _score;
    private bool _gameOver;
    private double _msAccumulator;
    private Random _rng = new(0);

    private ITexture? _head, _middle1, _middle2, _left, _right, _tail, _appleTex;

    public bool WantsExit => false;

    internal IReadOnlyList<(int X, int Y)> Cells => _cells;
    internal Heading CurrentHeading => _heading;
    internal (int X, int Y)? Apple => _apple;
    internal int Score => _score;
    internal bool IsGameOver => _gameOver;
    internal int Length => _cells.Count;

    /// <summary>Test hook: replace the snake (head first) and heading; the apple moves off it if needed.</summary>
    internal void SetState(IEnumerable<(int X, int Y)> cells, Heading heading)
    {
        _cells.Clear();
        _cells.AddRange(cells);
        _heading = heading;
        _pending = Turn.None;
        _gameOver = false;
        _msAccumulator = 0;
        if (_apple is null || _cells.Contains(_apple.Value)) SpawnApple();
    }

    /// <summary>Test hook: place the apple.</summary>
    internal void SetApple((int X, int Y)? apple) => _apple = apple;

    public void Load(DemoContext ctx)
    {
        _head = ctx.Textures.Get("Dan/Snake/snakeHead");
        _middle1 = ctx.Textures.Get("Dan/Snake/snakeMiddlePart1");
        _middle2 = ctx.Textures.Get("Dan/Snake/snakeMiddlePart2");
        _left = ctx.Textures.Get("Dan/Snake/snakeLeft");
        _right = ctx.Textures.Get("Dan/Snake/snakeRight");
        _tail = ctx.Textures.Get("Dan/Snake/snakeTail");
        _appleTex = ctx.Textures.Get("Dan/Snake/apple");
        _rng = ctx.Random;
        Restart();
    }

    /// <summary>
    /// The original's start (legacy Form1.cs:50-62): head at a random x and y in 1..18 heading right,
    /// body to its left, StartLength cells (head, three body, tail). The original indexed off the
    /// grid when x &lt; 4; the port wraps the body cells instead.
    /// </summary>
    private void Restart()
    {
        int hx = _rng.Next(1, 19);
        int hy = _rng.Next(1, 19);
        _cells.Clear();
        for (int i = 0; i < StartLength; i++)
            _cells.Add(((hx - i + Grid) % Grid, hy));
        _heading = Heading.Right;
        _pending = Turn.None;
        _score = 0;
        _gameOver = false;
        _msAccumulator = 0;
        SpawnApple();
    }

    public void Update(float dt, InputFrame input)
    {
        if (_gameOver)
        {
            if (input.WasPressed(Key.Enter)) Restart();
            return;
        }

        // Relative steering only: Up and Down mean nothing to a snake that turns left or right.
        if (input.WasPressed(Key.A) || input.WasPressed(Key.Left)) _pending = Turn.Left;
        if (input.WasPressed(Key.D) || input.WasPressed(Key.Right)) _pending = Turn.Right;

        // The epsilon lets 24 frames of 1/60 s land on exactly one 400 ms step.
        _msAccumulator += dt * 1000.0;
        while (_msAccumulator >= StepMs - 1e-6)
        {
            _msAccumulator -= StepMs;
            StepOnce();
            if (_gameOver) break;
        }
    }

    /// <summary>One 400 ms tick: turn, move with wrap, eat or crash.</summary>
    internal void StepOnce()
    {
        if (_gameOver) return;

        if (_pending == Turn.Left) _heading = LeftOf(_heading);
        else if (_pending == Turn.Right) _heading = RightOf(_heading);
        _pending = Turn.None;

        var (dx, dy) = Delta(_heading);
        var head = _cells[0];
        var next = ((head.X + dx + Grid) % Grid, (head.Y + dy + Grid) % Grid);
        bool eating = _apple is { } a && a == next;

        // The tail moves away this step unless the snake grows, so its cell is free to enter.
        int checkCount = eating ? _cells.Count : _cells.Count - 1;
        for (int i = 0; i < checkCount; i++)
        {
            if (_cells[i] == next)
            {
                _gameOver = true;
                return;
            }
        }

        _cells.Insert(0, next);
        if (eating)
        {
            _score++;
            SpawnApple();
        }
        else
        {
            _cells.RemoveAt(_cells.Count - 1);
        }
    }

    /// <summary>
    /// A random free cell (row-major scan, then one draw from the seeded Random). When the board is
    /// full there is no apple and play goes on.
    /// </summary>
    private void SpawnApple()
    {
        var free = new List<(int X, int Y)>();
        for (int y = 0; y < Grid; y++)
            for (int x = 0; x < Grid; x++)
                if (!_cells.Contains((x, y))) free.Add((x, y));
        _apple = free.Count == 0 ? null : free[_rng.Next(free.Count)];
    }

    public void Draw(IDraw2D d)
    {
        d.Begin(Matrix3x2.Identity);
        d.Rect(new RectangleF(0, 0, ScreenSize, ScreenSize), Background);

        if (_apple is { } apple && _appleTex != null)
            d.Sprite(_appleTex, new RectangleF(apple.X * Cell, apple.Y * Cell, Cell, Cell), null, Colour.White);

        int n = _cells.Count;
        if (n >= 2 && _tail != null)
            DrawCell(_tail, _cells[n - 1], DirectionOf(_cells[n - 1], _cells[n - 2]));

        for (int i = n - 2; i >= 1; i--)
        {
            var into = DirectionOf(_cells[i + 1], _cells[i]);
            var outOf = DirectionOf(_cells[i], _cells[i - 1]);
            if (into == outOf)
                DrawCell(i == 1 ? _middle1! : _middle2!, _cells[i], outOf);
            else if (outOf == LeftOf(into))
                DrawCell(_left!, _cells[i], into);
            else
                DrawCell(_right!, _cells[i], into);
        }

        if (n >= 1 && _head != null)
            DrawCell(_head, _cells[0], _heading);

        d.Text("Score: " + _score, new Vector2(8, 6), TextColour, 20f);
        d.Text(Credit2026, new Vector2(8, ScreenSize - 22), TextColour, 14f);

        if (_gameOver)
        {
            d.Rect(new RectangleF(100, 240, 400, 110), new Colour(255, 255, 255, 220));
            d.Text("Game over - score " + _score, new Vector2(ScreenSize / 2f, 254), TextColour, 32f, TextAlign.Centre);
            d.Text("Enter to play again", new Vector2(ScreenSize / 2f, 304), TextColour, 22f, TextAlign.Centre);
        }

        d.End();

        void DrawCell(ITexture tex, (int X, int Y) cell, Heading facing) =>
            d.Sprite(tex, new Vector2(cell.X * Cell + Cell / 2f, cell.Y * Cell + Cell / 2f), null, Colour.White,
                Rotation(facing), new Vector2(Cell / 2f, Cell / 2f), 1f, SpriteFlip.None, 0f);
    }

    public void Unload()
    {
    }

    private static Heading LeftOf(Heading h) => (Heading)(((int)h + 3) % 4);

    private static Heading RightOf(Heading h) => (Heading)(((int)h + 1) % 4);

    private static (int Dx, int Dy) Delta(Heading h) => h switch
    {
        Heading.Left => (-1, 0),
        Heading.Up => (0, -1),
        Heading.Right => (1, 0),
        _ => (0, 1),
    };

    /// <summary>Clockwise radians from the art's facing (right, MANIFEST.md:8): Right 0, Down pi/2, Left pi, Up 3pi/2.</summary>
    internal static float Rotation(Heading h) => (((int)h + 2) % 4) * MathF.PI / 2f;

    /// <summary>The heading that steps from <paramref name="from"/> to the neighbouring <paramref name="to"/>, wrap-aware.</summary>
    private static Heading DirectionOf((int X, int Y) from, (int X, int Y) to)
    {
        int dx = to.X - from.X;
        int dy = to.Y - from.Y;
        if (dx == 1 || dx == -(Grid - 1)) return Heading.Right;
        if (dx == -1 || dx == Grid - 1) return Heading.Left;
        if (dy == 1 || dy == -(Grid - 1)) return Heading.Down;
        return Heading.Up;
    }
}
