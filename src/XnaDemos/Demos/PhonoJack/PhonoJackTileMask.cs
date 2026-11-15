using XnaDemos.Framework;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>What a mask value means to the platformer characters.</summary>
public enum MaskClass
{
    /// <summary>0x00FFFFFF, transparent white (WorldCollisionCalculator.cs:20, BasePlatformerCharacter.cs:35).</summary>
    Clear,
    /// <summary>Anything that is not clear, sticky or off-grid.</summary>
    Solid,
    /// <summary>0xFF00FF00, opaque green: the wall-slide wall (BasePlatformerCharacter.cs:34).</summary>
    Sticky,
    /// <summary>1, the "NULL" value (BasePlatformerCharacter.cs:38): outside the world, or an empty cell.</summary>
    OffGrid,
}

/// <summary>
/// The per-tile pixel collision lookup of WorldCollisionCalculator.cs: the mask sheet
/// (L1-BGCol, same layout as the tile sheet) read on the CPU, and world point -> cell ->
/// flip-adjusted pixel in that cell's mask tile.
/// </summary>
public sealed class PhonoJackTileMask
{
    /// <summary>WorldCollisionCalculator.cs:20.</summary>
    public const uint ClearValue = 16777215; // 0x00FFFFFF
    /// <summary>BasePlatformerCharacter.cs:34.</summary>
    public const uint StickyValue = 4278255360; // 0xFF00FF00
    /// <summary>BasePlatformerCharacter.cs:38; WorldCollisionCalculator.cs:192-193.</summary>
    public const uint NullValue = 1;

    private readonly Image _sheet;
    private readonly PhonoJackLevel _level;

    public PhonoJackTileMask(Image sheet, PhonoJackLevel level)
    {
        // WorldCollisionCalculator.cs:76-85 reads (columns*tilewidth) x (rows*tileheight) pixels.
        if (sheet.Width < level.SheetColumns * level.TileWidth || sheet.Height < level.SheetRows * level.TileHeight)
            throw new ArgumentException(
                $"Mask sheet is {sheet.Width}x{sheet.Height}, needs {level.SheetColumns * level.TileWidth}x{level.SheetRows * level.TileHeight}.",
                nameof(sheet));
        _sheet = sheet;
        _level = level;
    }

    /// <summary>Loads the level's mask sheet through <see cref="IImages.LoadPixels"/> (exact RGBA).</summary>
    public static PhonoJackTileMask Load(IImages images, PhonoJackLevel level) =>
        new(images.LoadPixels(level.MaskSheetAsset), level);

    /// <summary>
    /// ReturnCollisionPoint (WorldCollisionCalculator.cs:124-194): the packed mask pixel under the
    /// world point, or 1 outside the world. Empty cells set CLEAR and then fall through to the final
    /// "return 1" (:170-174, :193), so they return 1 too; that is kept.
    /// </summary>
    public uint Raw(float worldX, float worldY)
    {
        // :128-129 truncate to int.
        int tileX = (int)worldX;
        int tileY = (int)worldY;

        // :132 inside the world only.
        if (tileX < 0 || tileX >= _level.WorldWidth || tileY < 0 || tileY >= _level.WorldHeight)
            return NullValue;

        // :136-166 subtract tile widths until inside one: column/row and the in-tile pixel.
        int tw = _level.TileWidth, th = _level.TileHeight;
        int column = tileX / tw, row = tileY / th;
        tileX -= column * tw;
        tileY -= row * th;

        int index = _level.TileIndex(column, row);
        // :170-174 an empty cell (index == number of tiles) falls through to return 1. Larger indices
        // would be outside the original's 13-tile mask array; they don't occur and also return 1 here.
        if (index >= _level.NumTilesOnSheet) return NullValue;

        switch (_level.FlipCode(column, row)) // :177-187
        {
            case PhonoJackLevel.FlipNone: return Pixel(index, tileX, tileY);
            case PhonoJackLevel.FlipHorizontal: return Pixel(index, tw - 1 - tileX, tileY);
            case PhonoJackLevel.FlipVertical: return Pixel(index, tileX, th - 1 - tileY);
            case PhonoJackLevel.FlipBoth: return Pixel(index, tw - 1 - tileX, th - 1 - tileY);
        }

        // :193 any other flip code falls through as well.
        return NullValue;
    }

    /// <summary>The class of the value under the world point.</summary>
    public MaskClass At(float worldX, float worldY) => Classify(Raw(worldX, worldY));

    /// <summary>The comparisons the characters make (BasePlatformerCharacter.cs:34-38, :231-233).</summary>
    public static MaskClass Classify(uint raw) => raw switch
    {
        ClearValue => MaskClass.Clear,
        StickyValue => MaskClass.Sticky,
        NullValue => MaskClass.OffGrid,
        _ => MaskClass.Solid,
    };

    /// <summary>
    /// XNA 3.1 Color.PackedValue: 0xAARRGGBB (the D3DCOLOR order that GetData&lt;uint&gt; returned,
    /// WorldCollisionCalculator.cs:85).
    /// </summary>
    public static uint Pack(Colour c) => ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;

    /// <summary>Mask tile <paramref name="index"/>'s pixel (x, y); tiles are row-major on the sheet (:99-107).</summary>
    private uint Pixel(int index, int x, int y)
    {
        var src = _level.SheetSourceRect(index);
        return Pack(_sheet.GetPixel(src.X + x, src.Y + y));
    }
}
