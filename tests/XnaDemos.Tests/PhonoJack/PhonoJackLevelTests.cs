using XnaDemos.Demos.PhonoJack;

namespace XnaDemos.Tests.PhonoJack;

public class PhonoJackLevelTests
{
    private const string LegacyDir = "legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData";

    [Fact]
    public void LevelIs17By6TilesOf256GivingA4352By1536World()
    {
        var level = PhonoJackLevel.LoadOriginal();
        Assert.Equal(17, level.TilesWide);
        Assert.Equal(6, level.TilesHigh);
        Assert.Equal(102, level.TileCount);
        Assert.Equal(256, level.TileWidth);
        Assert.Equal(256, level.TileHeight);
        Assert.Equal(4352, level.WorldWidth);
        Assert.Equal(1536, level.WorldHeight);
    }

    [Fact]
    public void CellsMatchSimpleLevelXml()
    {
        var level = PhonoJackLevel.LoadOriginal();
        // Row 0: <tile index="3" rotation="1" />, then 15 empties, then <tile index="2" rotation="0" />.
        Assert.Equal(3, level.TileIndex(0, 0));
        Assert.Equal(1, level.FlipCode(0, 0));
        Assert.Equal(13, level.TileIndex(1, 0));
        Assert.False(level.HasTile(1, 0));
        Assert.Equal(2, level.TileIndex(16, 0));
        Assert.Equal(0, level.FlipCode(16, 0));
        // Row 2 starts <tile index="2" rotation="3" />.
        Assert.Equal(2, level.TileIndex(0, 2));
        Assert.Equal(3, level.FlipCode(0, 2));
        // Row 3: index 3 at column 10, then five 0s and a 1.
        Assert.Equal(3, level.TileIndex(10, 3));
        Assert.Equal(new[] { 0, 0, 0, 0, 0, 1 }, Enumerable.Range(11, 6).Select(c => level.TileIndex(c, 3)).ToArray());
        // Row 5: <tile index="1" rotation="1" />, nine 0s, a 1, six empties.
        Assert.Equal(1, level.TileIndex(0, 5));
        Assert.Equal(1, level.FlipCode(0, 5));
        Assert.Equal(0, level.TileIndex(1, 5));
        Assert.Equal(1, level.TileIndex(10, 5));
        Assert.Equal(13, level.TileIndex(16, 5));

        // 4 x 4 sheet, 13 tiles; 102 cells of which the non-empty ones count the XML's non-13 entries.
        Assert.Equal(4, level.SheetRows);
        Assert.Equal(4, level.SheetColumns);
        Assert.Equal(13, level.NumTilesOnSheet);
        int used = 0;
        for (int r = 0; r < level.TilesHigh; r++)
            for (int c = 0; c < level.TilesWide; c++)
                if (level.HasTile(c, r)) used++;
        Assert.Equal(2 + 2 + 2 + 8 + 2 + 11, used);
    }

    [Fact]
    public void SheetSourceRectIsRowMajor()
    {
        var level = PhonoJackLevel.LoadOriginal();
        Assert.Equal(new System.Drawing.Rectangle(0, 0, 256, 256), level.SheetSourceRect(0));
        Assert.Equal(new System.Drawing.Rectangle(768, 0, 256, 256), level.SheetSourceRect(3));
        Assert.Equal(new System.Drawing.Rectangle(0, 256, 256, 256), level.SheetSourceRect(4));
        Assert.Equal(new System.Drawing.Rectangle(0, 768, 256, 256), level.SheetSourceRect(12));
    }

    [Fact]
    public void AssetsAndPlayerStartComeFromTheConfig()
    {
        var level = PhonoJackLevel.LoadOriginal();
        Assert.Equal("PhonoJack/level/L1-BG1", level.TileSheetAsset);
        Assert.Equal("PhonoJack/level/L1-BGCol", level.MaskSheetAsset);
        Assert.All(level.Layers, l => Assert.Equal("PhonoJack/level/L1-BG2", l.Asset));
        Assert.Equal(400, level.PlayerStartX);
        Assert.Equal(400, level.PlayerStartY);

        foreach (var asset in new[] { level.TileSheetAsset, level.MaskSheetAsset, level.Layers[0].Asset, PhonoJackBlimp.Asset, PhonoJackDemo.CursorAsset })
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "assets", asset + ".png")), asset);
    }

    [Fact]
    public void ParallaxTableMatchesTheConfig()
    {
        var layers = PhonoJackLevel.LoadOriginal().Layers;
        Assert.Equal(5, layers.Count);
        Assert.Equal(new[] { 0.008f, 0.035f, 0.042f, 0.052f, 0.07f }, layers.Select(l => l.VerticalFactor).ToArray());
        Assert.Equal(new[] { 0.04f, 0.08f, 0.12f, 0.17f, 0.3f }, layers.Select(l => l.HorizontalFactor).ToArray());
        Assert.Equal(new[] { 438, 435, 425, 415, -40 }, layers.Select(l => l.BottomOffset).ToArray());
        Assert.Equal(new[] { 2, 2, 1, 1, 3 }, layers.Select(l => l.TilesInLayer).ToArray());
        Assert.Equal(new[] { 1, 2, 1, 1, 1 }, layers.Select(l => l.TilesWide).ToArray());
        Assert.Equal(new[] { 2, 1, 1, 1, 3 }, layers.Select(l => l.TilesHigh).ToArray());
        Assert.All(layers, l =>
        {
            Assert.Equal(256, l.TileWidth);
            Assert.Equal(256, l.TileHeight); // "256, 256, ..." has spaces in the XML
            Assert.Equal(1024, l.SheetWidth);
            Assert.Equal(1024, l.SheetHeight);
        });
        Assert.Equal(new[] { 768, 512, 512 }, layers[4].SheetX);
        Assert.Equal(new[] { 256, 256, 512 }, layers[4].SheetY);
    }

    [Fact]
    public void TileGridsKeepTheOriginalsOddWayRoundFill()
    {
        // grid[row k, col j] = linear[j * maxwidth + k] with maxwidth 2, maxheight 3 (screenPlatformer.cs:246-256).
        var layers = PhonoJackLevel.LoadOriginal().Layers;
        // grid0 "0,1,0,0,0,0": two rows, tiles 0 then 1.
        Assert.Equal(0, layers[0].Grid[0, 0]);
        Assert.Equal(1, layers[0].Grid[1, 0]);
        // grid1 "0,0,0,1,0,0": column 1 of row 0 reads linear[2] = 0, not the 1 at linear[3].
        Assert.Equal(0, layers[1].Grid[0, 0]);
        Assert.Equal(0, layers[1].Grid[0, 1]);
        // grid4 "0,1,2,0,0,0": three rows, tiles 0, 1, 2.
        Assert.Equal(new[] { 0, 1, 2 }, new[] { layers[4].Grid[0, 0], layers[4].Grid[1, 0], layers[4].Grid[2, 0] });
        Assert.Equal(new System.Drawing.Rectangle(512, 512, 256, 256), layers[4].SourceRect(2, 0));
    }

    [Theory]
    [InlineData("SimpleLevelConfig.xml")]
    [InlineData("SimpleLevel.xml")]
    public void EmbeddedXmlIsTheLegacyFileVerbatim(string file)
    {
        var path = Path.Combine(HostBoundaryTests.RepoRoot(), LegacyDir, file);
        Assert.True(File.Exists(path), path);
        string embedded = file == "SimpleLevel.xml" ? PhonoJackLevelXml.SimpleLevel : PhonoJackLevelXml.SimpleLevelConfig;

        static string[] Lines(string text) => text.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.TrimEnd()).Reverse().SkipWhile(l => l.Length == 0).Reverse().ToArray();

        Assert.Equal(Lines(File.ReadAllText(path)), Lines(embedded));
        Assert.All(embedded, c => Assert.True(c == '\n' || c == '\r' || (c >= ' ' && c <= '~'), $"non-ASCII char {(int)c}"));
    }

    [Fact]
    public void ConfigGridMustAgreeWithTheLevelGrid()
    {
        var badConfig = PhonoJackLevelXml.SimpleLevelConfig.Replace("tileswide=\"17\"", "tileswide=\"16\"");
        Assert.Throws<InvalidDataException>(() => PhonoJackLevel.Parse(badConfig, PhonoJackLevelXml.SimpleLevel));
    }
}
