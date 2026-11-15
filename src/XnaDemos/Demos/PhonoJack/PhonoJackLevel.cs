using System.Drawing;
using System.Globalization;
using System.Xml.Linq;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// One scrolling background layer from SimpleLevelConfig.xml:41-62 (screenPlatformer.cs:218-271).
/// <see cref="Grid"/> is [row, column] into this layer's tile list; <see cref="SheetX"/>/<see cref="SheetY"/>
/// give each listed tile's top-left on the sheet.
/// </summary>
public sealed record PhonoJackParallaxLayer(
    string Asset,
    int TilesInLayer,
    int TilesWide,
    int TilesHigh,
    int SheetWidth,
    int SheetHeight,
    int TileWidth,
    int TileHeight,
    float VerticalFactor,
    float HorizontalFactor,
    int BottomOffset,
    int[] SheetX,
    int[] SheetY,
    int[,] Grid)
{
    /// <summary>Sheet rectangle of the layer tile at grid [row, column].</summary>
    public Rectangle SourceRect(int row, int column)
    {
        int tile = Grid[row, column];
        return new Rectangle(SheetX[tile], SheetY[tile], TileWidth, TileHeight);
    }
}

/// <summary>
/// The PhonoJack level as plain data: the playing-layer tile grid with flips, the tile sheet
/// layout, the player start and the 5 parallax layers. Parsed from the original XML
/// (<see cref="PhonoJackLevelXml"/>) the way screenPlatformer.cs:113-279 reads it. No drawing
/// types, so later tickets (player, enemies) can reuse it.
/// </summary>
public sealed class PhonoJackLevel
{
    /// <summary>Flip codes as stored in SimpleLevel.xml "rotation" (TiledLevelLayer.cs:665-674).</summary>
    public const int FlipNone = 0, FlipHorizontal = 1, FlipVertical = 2, FlipBoth = 3;

    private readonly int[,] _index;
    private readonly int[,] _flip;

    private PhonoJackLevel(int tilesWide, int tilesHigh, int[,] index, int[,] flip)
    {
        TilesWide = tilesWide;
        TilesHigh = tilesHigh;
        _index = index;
        _flip = flip;
    }

    /// <summary>SimpleLevel.xml griddimensions width (screenPlatformer.cs:154-155); = config grid tileswide (SimpleLevelConfig.xml:22).</summary>
    public int TilesWide { get; }
    /// <summary>SimpleLevel.xml griddimensions height (screenPlatformer.cs:157-158); = config grid tileshigh (SimpleLevelConfig.xml:22).</summary>
    public int TilesHigh { get; }
    public int TileCount => TilesWide * TilesHigh;

    /// <summary>256 (SimpleLevelConfig.xml:23, screenPlatformer.cs:181).</summary>
    public int TileWidth { get; private init; }
    /// <summary>256 (SimpleLevelConfig.xml:23, screenPlatformer.cs:182).</summary>
    public int TileHeight { get; private init; }

    /// <summary>TilesWide * TileWidth (screenPlatformer.cs:183).</summary>
    public int WorldWidth => TilesWide * TileWidth;
    /// <summary>TilesHigh * TileHeight (screenPlatformer.cs:184).</summary>
    public int WorldHeight => TilesHigh * TileHeight;

    /// <summary>Tile sheet rows, 4 (SimpleLevelConfig.xml:34).</summary>
    public int SheetRows { get; private init; }
    /// <summary>Tile sheet columns, 4 (SimpleLevelConfig.xml:34).</summary>
    public int SheetColumns { get; private init; }
    /// <summary>13 (SimpleLevelConfig.xml:34). An index equal to this is an empty cell (TiledLevelLayer.cs:286, WorldCollisionCalculator.cs:170).</summary>
    public int NumTilesOnSheet { get; private init; }

    /// <summary>Playing-layer sheet, "/LevelOne/L1-BG1" (SimpleLevelConfig.xml:34) as an asset path.</summary>
    public string TileSheetAsset { get; private init; } = "";
    /// <summary>Mask sheet, "Content/LevelOne/L1-BGCol" (SimpleLevelConfig.xml:36) as an asset path.</summary>
    public string MaskSheetAsset { get; private init; } = "";

    /// <summary>Player start, 400 (SimpleLevelConfig.xml:66).</summary>
    public int PlayerStartX { get; private init; }
    /// <summary>Player start, 400 (SimpleLevelConfig.xml:67).</summary>
    public int PlayerStartY { get; private init; }

    /// <summary>The 5 background layers, back to front (SimpleLevelConfig.xml:41-62).</summary>
    public IReadOnlyList<PhonoJackParallaxLayer> Layers { get; private init; } = Array.Empty<PhonoJackParallaxLayer>();

    /// <summary>Tile index of the cell; rows in XML order, cells left to right (screenPlatformer.cs:140-179).</summary>
    public int TileIndex(int column, int row) => _index[column, row];

    /// <summary>Flip code 0-3 of the cell (screenPlatformer.cs:165-168).</summary>
    public int FlipCode(int column, int row) => _flip[column, row];

    /// <summary>True when the cell holds a tile to draw: index below the sheet's tile count (TiledLevelLayer.cs:286).</summary>
    public bool HasTile(int column, int row) => _index[column, row] < NumTilesOnSheet;

    /// <summary>
    /// Sheet rectangle of tile <paramref name="tileIndex"/>: tiles are numbered row-major across the
    /// sheet (TiledLevelLayer.cs:158-183; masks the same, WorldCollisionCalculator.cs:99-107).
    /// </summary>
    public Rectangle SheetSourceRect(int tileIndex) =>
        new(tileIndex % SheetColumns * TileWidth, tileIndex / SheetColumns * TileHeight, TileWidth, TileHeight);

    /// <summary>The level from the embedded copies of the original XML.</summary>
    public static PhonoJackLevel LoadOriginal() =>
        Parse(PhonoJackLevelXml.SimpleLevelConfig, PhonoJackLevelXml.SimpleLevel);

    /// <summary>Parses the config XML and the level grid XML.</summary>
    public static PhonoJackLevel Parse(string configXml, string levelXml)
    {
        var config = XDocument.Parse(configXml).Root ?? throw new InvalidDataException("Empty level config.");
        var levelRoot = XDocument.Parse(levelXml).Root ?? throw new InvalidDataException("Empty level grid.");

        // Grid (screenPlatformer.cs:140-179): rows in XML order, tiles left to right.
        var dims = levelRoot.Element("Properties")?.Element("griddimensions")
                   ?? throw new InvalidDataException("SimpleLevel: no griddimensions.");
        int wide = Int(dims, "width");
        int high = Int(dims, "height");
        var index = new int[wide, high];
        var flip = new int[wide, high];
        var rows = levelRoot.Element("LevelTileGrid")?.Elements("Row").ToList()
                   ?? throw new InvalidDataException("SimpleLevel: no LevelTileGrid.");
        if (rows.Count != high) throw new InvalidDataException($"SimpleLevel: {rows.Count} rows, griddimensions says {high}.");
        for (int r = 0; r < high; r++)
        {
            var tiles = rows[r].Elements("tile").ToList();
            if (tiles.Count != wide) throw new InvalidDataException($"SimpleLevel: row {r} has {tiles.Count} tiles, griddimensions says {wide}.");
            for (int c = 0; c < wide; c++)
            {
                index[c, r] = Int(tiles[c], "index");
                flip[c, r] = Int(tiles[c], "rotation");
            }
        }

        var props = Req(config, "Properties");
        var dimension = Req(props, "Dimension");
        var grid = Req(dimension, "grid");
        // The original reads the size from SimpleLevel.xml only (the config lines are commented out,
        // screenPlatformer.cs:192-193); the config grid is checked here so the two can't disagree.
        if (Int(grid, "tileswide") != wide || Int(grid, "tileshigh") != high)
            throw new InvalidDataException("SimpleLevelConfig grid disagrees with SimpleLevel griddimensions.");
        var tile = Req(dimension, "tile");

        var playing = Req(Req(props, "Layers"), "PlayingLayer");
        var sheets = Req(playing, "tilesheets");
        var masks = Req(playing, "masksheets");

        var bg = Req(Req(props, "Layers"), "Background");
        int layers = Int(Req(bg, "numberofbglayers"), "value");
        var files = Strings(Req(bg, "backgroundfilenames"), "value", layers);
        var tilesIn = Ints(Req(bg, "backgroundnumtilesinlayer"), "value", layers);
        var tilesWide = Ints(Req(bg, "backgroundlayernumbertileswide"), "value", layers);
        var tilesHigh = Ints(Req(bg, "backgroundlayernumbertileshigh"), "value", layers);
        var sheetW = Ints(Req(bg, "backgroundtilessheetwidth"), "value", layers);
        var sheetH = Ints(Req(bg, "backgroundtilesheetheight"), "value", layers);
        var tileW = Ints(Req(bg, "backgroundtilewidth"), "value", layers);
        var tileH = Ints(Req(bg, "backgroundtileheight"), "value", layers);
        var vFactor = Floats(Req(bg, "backgroundverticalscrollfactor"), "value", layers);
        var hFactor = Floats(Req(bg, "backgroundhorizontalscrollfactor"), "value", layers);
        var bottom = Ints(Req(bg, "backgroundinitialbottomedgefromfloor"), "value", layers);

        var grids = Req(bg, "backgroundtilegrids");
        int maxWidth = Int(grids, "maxwidth");
        int maxHeight = Int(grids, "maxheight");
        int maxNum = Int(grids, "maxnum");
        var posX = Req(bg, "backgroundtilesheetpositionsx");
        var posY = Req(bg, "backgroundtilesheetpositionsy");

        var list = new List<PhonoJackParallaxLayer>(layers);
        for (int i = 0; i < layers; i++)
        {
            // screenPlatformer.cs:246-256, the "odd way round" fill kept exactly:
            // grid[row k, column j] = linear[j * maxwidth + k].
            var linear = Ints(grids, "grid" + i.ToString(CultureInfo.InvariantCulture), maxWidth * maxHeight);
            var g = new int[maxHeight, maxWidth];
            for (int j = 0; j < maxWidth; j++)
                for (int k = 0; k < maxHeight; k++)
                    g[k, j] = linear[(j * maxWidth) + k];

            // screenPlatformer.cs:264-271.
            var sx = Ints(posX, "grid" + i.ToString(CultureInfo.InvariantCulture), maxNum);
            var sy = Ints(posY, "grid" + i.ToString(CultureInfo.InvariantCulture), maxNum);

            list.Add(new PhonoJackParallaxLayer(AssetPath(files[i]), tilesIn[i], tilesWide[i], tilesHigh[i],
                sheetW[i], sheetH[i], tileW[i], tileH[i], vFactor[i], hFactor[i], bottom[i], sx, sy, g));
        }

        var player = Req(props, "Player");

        return new PhonoJackLevel(wide, high, index, flip)
        {
            TileWidth = Int(tile, "width"),
            TileHeight = Int(tile, "height"),
            SheetRows = Int(sheets, "rows"),
            SheetColumns = Int(sheets, "columns"),
            // One sheet in this level ("number" = 1); its tile count is the empty-cell index.
            NumTilesOnSheet = Ints(sheets, "numtilesonsheet", 1)[0],
            TileSheetAsset = AssetPath(Strings(sheets, "filenames", 1)[0]),
            MaskSheetAsset = AssetPath(Strings(masks, "filenames", 1)[0]),
            PlayerStartX = Int(Req(player, "startx"), "value"),
            PlayerStartY = Int(Req(player, "starty"), "value"),
            Layers = list,
        };
    }

    /// <summary>
    /// The original's content names ("/LevelOne/L1-BG1", "Content/LevelOne/L1-BGCol") to this
    /// port's asset paths (assets/PhonoJack/MANIFEST.md, Level table): "PhonoJack/level/&lt;file&gt;".
    /// </summary>
    public static string AssetPath(string contentName)
    {
        var name = contentName.Replace('\\', '/').Trim();
        if (!name.Contains("LevelOne/", StringComparison.Ordinal))
            throw new InvalidDataException($"Unexpected level content name: {contentName}");
        return "PhonoJack/level/" + name[(name.LastIndexOf('/') + 1)..];
    }

    private static XElement Req(XElement parent, string name) =>
        parent.Element(name) ?? throw new InvalidDataException($"Level config: no <{name}> under <{parent.Name}>.");

    private static string Attr(XElement e, string name) =>
        e.Attribute(name)?.Value ?? throw new InvalidDataException($"Level config: <{e.Name}> has no {name}.");

    private static int Int(XElement e, string name) =>
        int.Parse(Attr(e, name).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture);

    private static string[] Strings(XElement e, string name, int count)
    {
        var parts = Attr(e, name).Split(',').Select(s => s.Trim()).ToArray();
        if (parts.Length < count) throw new InvalidDataException($"<{e.Name} {name}> has {parts.Length} items, needs {count}.");
        return parts.Take(count).ToArray();
    }

    private static int[] Ints(XElement e, string name, int count) =>
        Strings(e, name, count).Select(s => int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture)).ToArray();

    private static float[] Floats(XElement e, string name, int count) =>
        Strings(e, name, count).Select(s => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
}
