using XnaDemos.Demos.PhonoJack;
using XnaDemos.Framework;

namespace XnaDemos.Tests.PhonoJack;

public class PhonoJackMaskTests
{
    private static readonly PhonoJackLevel Level = PhonoJackLevel.LoadOriginal();
    private static readonly Image Sheet = new StbImages(AppContext.BaseDirectory).LoadPixels("PhonoJack/level/L1-BGCol");
    private static readonly PhonoJackTileMask Mask = new(Sheet, Level);

    /// <summary>The first cell (row-major) that uses <paramref name="tile"/> unflipped.</summary>
    private static (int Column, int Row) UnflippedCellUsing(int tile)
    {
        for (int r = 0; r < Level.TilesHigh; r++)
            for (int c = 0; c < Level.TilesWide; c++)
                if (Level.TileIndex(c, r) == tile && Level.FlipCode(c, r) == 0) return (c, r);
        throw new InvalidOperationException($"no unflipped cell uses tile {tile}");
    }

    /// <summary>
    /// Scans the mask sheet inside the tiles the level uses (0-3) for a pixel whose packed value
    /// satisfies <paramref name="wanted"/>; returns the world point (pixel centre) in an unflipped
    /// cell using that tile, and the packed value. Found at test time because nobody can see the PNG.
    /// </summary>
    private static (float X, float Y, uint Raw)? FindWorldPoint(Func<uint, bool> wanted)
    {
        for (int tile = 0; tile <= 3; tile++)
        {
            var src = Level.SheetSourceRect(tile);
            var (c, r) = UnflippedCellUsing(tile);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                {
                    uint raw = PhonoJackTileMask.Pack(Sheet.GetPixel(src.X + x, src.Y + y));
                    if (wanted(raw))
                        return (c * Level.TileWidth + x + 0.5f, r * Level.TileHeight + y + 0.5f, raw);
                }
        }
        return null;
    }

    [Fact]
    public void MaskSheetIsTheTileSheetSize()
    {
        Assert.Equal(1024, Sheet.Width);
        Assert.Equal(1024, Sheet.Height);
    }

    [Fact]
    public void SolidPointFromTheSheetReadsSolid()
    {
        var p = FindWorldPoint(v => v != PhonoJackTileMask.ClearValue && v != PhonoJackTileMask.StickyValue && v != PhonoJackTileMask.NullValue);
        Assert.True(p.HasValue, "no solid pixel in mask tiles 0-3");
        Assert.Equal(p!.Value.Raw, Mask.Raw(p.Value.X, p.Value.Y));
        Assert.Equal(MaskClass.Solid, Mask.At(p.Value.X, p.Value.Y));
    }

    [Fact]
    public void ClearPointFromTheSheetReadsClear()
    {
        // The original's CLEAR is exactly transparent white, 0x00FFFFFF (WorldCollisionCalculator.cs:20).
        var p = FindWorldPoint(v => v == PhonoJackTileMask.ClearValue);
        Assert.True(p.HasValue, "no 0x00FFFFFF pixel in mask tiles 0-3: the mask PNG would never read clear");
        Assert.Equal(PhonoJackTileMask.ClearValue, Mask.Raw(p!.Value.X, p.Value.Y));
        Assert.Equal(MaskClass.Clear, Mask.At(p.Value.X, p.Value.Y));
    }

    [Fact]
    public void StickyPointFromTheSheetReadsSticky()
    {
        var p = FindWorldPoint(v => v == PhonoJackTileMask.StickyValue);
        // The sheet shows green wall strips in tiles 1-3; the original's GREEN is exactly opaque 0xFF00FF00.
        Assert.True(p.HasValue, "no exact 0xFF00FF00 pixel in mask tiles 0-3: sticky walls would never be found");
        Assert.Equal(PhonoJackTileMask.StickyValue, Mask.Raw(p!.Value.X, p.Value.Y));
        Assert.Equal(MaskClass.Sticky, Mask.At(p.Value.X, p.Value.Y));
    }

    [Theory]
    [InlineData(1000f, 300f)]   // column 3, row 1: index 13, an empty cell
    [InlineData(4000f, 1400f)]  // column 15, row 5: empty
    [InlineData(-1f, 10f)]      // left of the world
    [InlineData(4352f, 10f)]    // right of the world
    [InlineData(10f, 1536f)]    // below the world
    [InlineData(10f, -1f)]      // above the world
    public void EmptyCellsAndOffWorldPointsReturnOne(float x, float y)
    {
        Assert.Equal(1u, Mask.Raw(x, y));
        Assert.Equal(MaskClass.OffGrid, Mask.At(x, y));
    }

    [Fact]
    public void HorizontallyFlippedCellMirrorsX()
    {
        // Cell (0,0): tile 3, flip 1 -> pixel (255 - x, y) of tile 3 (WorldCollisionCalculator.cs:181-182).
        foreach (var (x, y) in new[] { (0, 0), (5, 100), (200, 30), (255, 255), (128, 7) })
        {
            uint expected = PhonoJackTileMask.Pack(Sheet.GetPixel(768 + 255 - x, y));
            Assert.Equal(expected, Mask.Raw(x + 0.9f, y + 0.9f));
        }
    }

    [Fact]
    public void BothWaysFlippedCellMirrorsXAndY()
    {
        // Cell (0,2): tile 2, flip 3 -> pixel (255 - x, 255 - y) of tile 2 (WorldCollisionCalculator.cs:185-186).
        foreach (var (x, y) in new[] { (0, 0), (5, 100), (200, 30), (255, 255), (128, 7) })
        {
            uint expected = PhonoJackTileMask.Pack(Sheet.GetPixel(512 + 255 - x, 255 - y));
            Assert.Equal(expected, Mask.Raw(x, 512 + y));
        }
    }

    [Fact]
    public void UnflippedCellReadsTheTileDirectly()
    {
        // Cell (1,5): tile 0, flip 0.
        foreach (var (x, y) in new[] { (0, 0), (5, 100), (200, 30), (255, 255) })
            Assert.Equal(PhonoJackTileMask.Pack(Sheet.GetPixel(x, y)), Mask.Raw(256 + x, 1280 + y));
    }

    [Fact]
    public void ClassifyUsesTheOriginalsValues()
    {
        Assert.Equal(MaskClass.Clear, PhonoJackTileMask.Classify(16777215));
        Assert.Equal(MaskClass.Sticky, PhonoJackTileMask.Classify(4278255360));
        Assert.Equal(MaskClass.OffGrid, PhonoJackTileMask.Classify(1));
        Assert.Equal(MaskClass.Solid, PhonoJackTileMask.Classify(0xFF000000));
        Assert.Equal(MaskClass.Solid, PhonoJackTileMask.Classify(0xFFFFFFFF)); // opaque white is not clear
        Assert.Equal(MaskClass.Solid, PhonoJackTileMask.Classify(0));
    }

    [Fact]
    public void PackIsXna31ArgbOrder()
    {
        Assert.Equal(0x04010203u, PhonoJackTileMask.Pack(new Colour(1, 2, 3, 4)));
        Assert.Equal(PhonoJackTileMask.StickyValue, PhonoJackTileMask.Pack(new Colour(0, 255, 0, 255)));
        Assert.Equal(PhonoJackTileMask.ClearValue, PhonoJackTileMask.Pack(new Colour(255, 255, 255, 0)));
    }
}
