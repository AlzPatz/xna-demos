using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Shmup;

/// <summary>One background tile. legacy Level/Tile.cs:11-16</summary>
internal sealed class ShmupTile
{
    internal RectangleF Source;
    internal bool Flip;
    internal Vector2 Position;
}

/// <summary>
/// Port of legacy/Shmup/PhonoSmush/Level/BackLayer.cs: 20 rows of 20 random 128 px circuit tiles
/// scrolling left at 0.4 px per ms.
/// </summary>
internal sealed class ShmupBackLayer
{
    /// <summary>Pixels per millisecond. legacy BackLayer.cs:14</summary>
    internal static readonly Vector2 Trajectory = new(-0.4f, 0);
    /// <summary>legacy BackLayer.cs:19</summary>
    internal const int TileSize = 128;
    /// <summary>Rows, and tiles per row. legacy BackLayer.cs:20</summary>
    internal const int TileCount = 20;

    private readonly ITexture _texture;
    private readonly Random _rand;
    private readonly List<ShmupTile>[] _tiles;

    internal ShmupBackLayer(ITexture texture, Random rand)
    {
        _texture = texture;
        _rand = rand;

        // legacy BackLayer.cs:22-41
        int y = -(4 * TileSize); // legacy BackLayer.cs:24
        _tiles = new List<ShmupTile>[TileCount];
        for (int i = 0; i < _tiles.Length; i++)
        {
            int x = -TileSize; // legacy BackLayer.cs:29
            y += TileSize;
            _tiles[i] = new List<ShmupTile>();
            for (int j = 0; j < TileCount; j++)
            {
                x += TileSize;
                _tiles[i].Add(RandomTile(new Vector2(x, y)));
            }
        }
    }

    /// <summary>The rows of tiles, read-only for tests.</summary>
    internal IReadOnlyList<IReadOnlyList<ShmupTile>> Rows => _tiles;

    /// <summary>legacy BackLayer.cs:43-55</summary>
    private ShmupTile RandomTile(Vector2 position)
    {
        int x = _rand.Next(0, 3); // legacy BackLayer.cs:47 (sheet columns 0-2)
        int y = _rand.Next(0, 1); // legacy BackLayer.cs:48 (always row 0)
        return new ShmupTile
        {
            Source = new RectangleF(x * TileSize, y * TileSize, TileSize, TileSize), // legacy BackLayer.cs:50
            Position = position,
            Flip = Convert.ToBoolean(_rand.Next(0, 2)), // legacy BackLayer.cs:52
        };
    }

    /// <summary>legacy BackLayer.cs:63-87; <paramref name="ms"/> is the step in milliseconds.</summary>
    internal void Update(float ms)
    {
        // As in the original, respawned tiles get a row y counted from 0 (legacy BackLayer.cs:65, :83)
        // although the rows were built from -384 (legacy BackLayer.cs:24, :30). Kept as the original has it.
        int y = 0;
        int index = 0;
        foreach (var col in _tiles)
        {
            bool spawn = false;
            for (int i = 0; i < col.Count; i++)
            {
                col[i].Position += Trajectory * ms;            // legacy BackLayer.cs:73
                if (col[i].Position.X < -(4 * TileSize))       // legacy BackLayer.cs:74
                {
                    index = i;
                    spawn = true;
                }
            }
            if (spawn)
            {
                col.RemoveAt(index);                                                         // legacy BackLayer.cs:82
                col.Add(RandomTile(new Vector2(col[col.Count - 1].Position.X + TileSize, y))); // legacy BackLayer.cs:83
            }
            y += TileSize;
        }
    }

    /// <summary>legacy BackLayer.cs:89-103</summary>
    internal void Draw(IDraw2D d)
    {
        foreach (var col in _tiles)
        {
            foreach (var tile in col)
            {
                var flip = tile.Flip ? SpriteFlip.FlipHorizontally : SpriteFlip.None;
                d.Sprite(_texture, tile.Position, tile.Source, Colour.White, 0.0f, Vector2.Zero, 1.0f, flip, 1.0f);
            }
        }
    }
}

/// <summary>
/// Port of legacy/Shmup/PhonoSmush/Level/ForeLayer.cs: eight 256 px tile strips (walls, borders and
/// pipes above and below the play area) scrolling left at 0.3 px per ms.
/// </summary>
internal sealed class ShmupForeLayer
{
    /// <summary>Pixels per millisecond. legacy ForeLayer.cs:14</summary>
    internal static readonly Vector2 Trajectory = new(-0.3f, 0);
    /// <summary>legacy ForeLayer.cs:27</summary>
    internal const int TileSize = 256;
    /// <summary>Columns. legacy ForeLayer.cs:28</summary>
    internal const int TileCount = 8;
    /// <summary>legacy ForeLayer.cs:29</summary>
    internal const int CanvasStart = -580;
    /// <summary>legacy ForeLayer.cs:30</summary>
    internal const int CanvasPlaying = 600;

    /// <summary>legacy ForeLayer.cs:32-37</summary>
    private enum TileType
    {
        Walls,
        Borders,
        Pipes,
    }

    private readonly ITexture _texture;
    private readonly Random _rand;

    // legacy ForeLayer.cs:17-24
    private readonly List<ShmupTile> _upperWall1 = new();
    private readonly List<ShmupTile> _upperWall = new();
    private readonly List<ShmupTile> _upperBorder = new();
    private readonly List<ShmupTile> _upperPipes = new();
    private readonly List<ShmupTile> _lowerWall = new();
    private readonly List<ShmupTile> _lowerWall1 = new();
    private readonly List<ShmupTile> _lowerBorder = new();
    private readonly List<ShmupTile> _lowerPipes = new();

    internal ShmupForeLayer(ITexture texture, Random rand)
    {
        _texture = texture;
        _rand = rand;

        // legacy ForeLayer.cs:39-75
        int y;
        int x = -(2 * TileSize); // legacy ForeLayer.cs:42
        for (int i = 0; i < TileCount; i++)
        {
            y = CanvasStart;
            _upperWall1.Add(RandomTile(new Vector2(x, y), TileType.Walls, false));
            y += TileSize;
            _upperWall.Add(RandomTile(new Vector2(x, y), TileType.Walls, false));
            y += TileSize;
            _upperPipes.Add(RandomTile(new Vector2(x, y + TileSize / 4), TileType.Pipes, false));  // legacy ForeLayer.cs:63
            _upperBorder.Add(RandomTile(new Vector2(x, y), TileType.Borders, false));
            y += CanvasPlaying;
            _lowerPipes.Add(RandomTile(new Vector2(x, y - TileSize / 4), TileType.Pipes, true));   // legacy ForeLayer.cs:66
            _lowerBorder.Add(RandomTile(new Vector2(x, y), TileType.Borders, true));
            y += TileSize;
            _lowerWall.Add(RandomTile(new Vector2(x, y), TileType.Walls, true));
            y += TileSize;
            _lowerWall1.Add(RandomTile(new Vector2(x, y), TileType.Walls, true));

            x += TileSize;
        }
    }

    internal IReadOnlyList<ShmupTile> UpperWall1 => _upperWall1;
    internal IReadOnlyList<ShmupTile> UpperWall => _upperWall;
    internal IReadOnlyList<ShmupTile> UpperBorder => _upperBorder;
    internal IReadOnlyList<ShmupTile> UpperPipes => _upperPipes;
    internal IReadOnlyList<ShmupTile> LowerWall => _lowerWall;
    internal IReadOnlyList<ShmupTile> LowerWall1 => _lowerWall1;
    internal IReadOnlyList<ShmupTile> LowerBorder => _lowerBorder;
    internal IReadOnlyList<ShmupTile> LowerPipes => _lowerPipes;

    /// <summary>All eight strips, in field order.</summary>
    internal IReadOnlyList<IReadOnlyList<ShmupTile>> Strips => new IReadOnlyList<ShmupTile>[]
    {
        _upperWall1, _upperWall, _upperBorder, _upperPipes, _lowerWall, _lowerWall1, _lowerBorder, _lowerPipes,
    };

    /// <summary>legacy ForeLayer.cs:77-104</summary>
    private ShmupTile RandomTile(Vector2 position, TileType type, bool flip)
    {
        int x = 0;
        int y = 0;
        switch (type)
        {
            case TileType.Borders:
                x = _rand.Next(0, 4); // legacy ForeLayer.cs:87
                y = 0;                // legacy ForeLayer.cs:88
                break;
            case TileType.Pipes:
                x = _rand.Next(0, 4); // legacy ForeLayer.cs:91
                y = 3;                // legacy ForeLayer.cs:92
                break;
            case TileType.Walls:
                x = _rand.Next(0, 4); // legacy ForeLayer.cs:95
                y = _rand.Next(1, 2); // legacy ForeLayer.cs:96 (always row 1)
                break;
        }
        return new ShmupTile
        {
            Source = new RectangleF(x * TileSize, y * TileSize, TileSize, TileSize), // legacy ForeLayer.cs:100
            Position = position,
            Flip = flip,
        };
    }

    /// <summary>legacy ForeLayer.cs:112-162; <paramref name="ms"/> is the step in milliseconds.</summary>
    internal void Update(float ms)
    {
        int index = 0;
        bool spawn = false;
        for (int i = 0; i < TileCount; i++)
        {
            var step = Trajectory * ms; // legacy ForeLayer.cs:120-127
            _upperWall1[i].Position += step;
            _upperWall[i].Position += step;
            _upperPipes[i].Position += step;
            _upperBorder[i].Position += step;
            _lowerPipes[i].Position += step;
            _lowerBorder[i].Position += step;
            _lowerWall[i].Position += step;
            _lowerWall1[i].Position += step;

            if (_upperWall[i].Position.X < -(2 * TileSize)) // legacy ForeLayer.cs:129
            {
                index = i;
                spawn = true;
            }
        }
        if (spawn)
        {
            // legacy ForeLayer.cs:138-145
            _upperWall1.RemoveAt(index);
            _upperWall.RemoveAt(index);
            _upperBorder.RemoveAt(index);
            _upperPipes.RemoveAt(index);
            _lowerPipes.RemoveAt(index);
            _lowerBorder.RemoveAt(index);
            _lowerWall.RemoveAt(index);
            _lowerWall1.RemoveAt(index);

            // legacy ForeLayer.cs:147-160. The lower pipes take their x from the upper pipes (:155) and
            // respawned lower tiles get flip false; both as the original (Draw ignores Tile.Flip here).
            int y = CanvasStart;
            _upperWall1.Add(RandomTile(new Vector2(_upperWall1[_upperWall1.Count - 1].Position.X + TileSize, y), TileType.Walls, false));
            y += TileSize;
            _upperWall.Add(RandomTile(new Vector2(_upperWall[_upperWall.Count - 1].Position.X + TileSize, y), TileType.Walls, false));
            y += TileSize;
            _upperPipes.Add(RandomTile(new Vector2(_upperPipes[_upperPipes.Count - 1].Position.X + TileSize, y + TileSize / 4), TileType.Pipes, false));
            _upperBorder.Add(RandomTile(new Vector2(_upperBorder[_upperBorder.Count - 1].Position.X + TileSize, y), TileType.Borders, false));
            y += CanvasPlaying;
            _lowerPipes.Add(RandomTile(new Vector2(_upperPipes[_lowerPipes.Count - 1].Position.X + TileSize, y - TileSize / 4), TileType.Pipes, false));
            _lowerBorder.Add(RandomTile(new Vector2(_lowerBorder[_lowerBorder.Count - 1].Position.X + TileSize, y), TileType.Borders, false));
            y += TileSize;
            _lowerWall.Add(RandomTile(new Vector2(_lowerWall[_lowerWall.Count - 1].Position.X + TileSize, y), TileType.Walls, false));
            y += TileSize;
            _lowerWall1.Add(RandomTile(new Vector2(_lowerWall1[_lowerWall1.Count - 1].Position.X + TileSize, y), TileType.Walls, false));
        }
    }

    /// <summary>Draw order and per-strip flips. legacy ForeLayer.cs:164-198</summary>
    internal void Draw(IDraw2D d)
    {
        DrawStrip(d, _upperWall1, SpriteFlip.FlipVertically);  // :166-169
        DrawStrip(d, _upperWall, SpriteFlip.FlipVertically);   // :170-173
        DrawStrip(d, _lowerWall, SpriteFlip.None);             // :174-177
        DrawStrip(d, _upperPipes, SpriteFlip.FlipVertically);  // :178-181
        DrawStrip(d, _lowerPipes, SpriteFlip.None);            // :182-185
        DrawStrip(d, _upperBorder, SpriteFlip.FlipVertically); // :186-189
        DrawStrip(d, _lowerBorder, SpriteFlip.None);           // :190-193
        DrawStrip(d, _lowerWall1, SpriteFlip.None);            // :194-197
    }

    private void DrawStrip(IDraw2D d, List<ShmupTile> strip, SpriteFlip flip)
    {
        foreach (var tile in strip)
            d.Sprite(_texture, tile.Position, tile.Source, Colour.White, 0.0f, Vector2.Zero, 1.0f, flip, 1.0f);
    }
}
