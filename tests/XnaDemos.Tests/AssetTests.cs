using XnaDemos.Framework;

namespace XnaDemos.Tests;

public class AssetTests
{
    private const string MenuScreen = "GrappleGranny/menuscreen";
    private static string MenuScreenPath => Path.Combine(AppContext.BaseDirectory, "assets", "GrappleGranny", "menuscreen.png");

    [Fact]
    public void MenuScreenIsInBuildOutput() => Assert.True(File.Exists(MenuScreenPath), MenuScreenPath);

    [Fact]
    public void TexturesGetReportsSizeWithoutGpu()
    {
        var textures = new AssetTextures(AppContext.BaseDirectory);
        var tex = textures.Get(MenuScreen);
        Assert.Equal(MenuScreen, tex.Name);
        Assert.Equal(800, tex.Width);
        Assert.Equal(480, tex.Height);
        Assert.Same(tex, textures.Get(MenuScreen)); // cached
    }

    [Fact]
    public void MissingTextureNamesThePath()
    {
        var ex = Assert.Throws<FileNotFoundException>(() => new AssetTextures(AppContext.BaseDirectory).Get("Nope/missing"));
        Assert.Contains("missing.png", ex.Message);
    }

    [Fact]
    public void LoadPixelsMatchesAnIndependentDecode()
    {
        var img = new StbImages(AppContext.BaseDirectory).LoadPixels(MenuScreen);
        Assert.Equal(800, img.Width);
        Assert.Equal(480, img.Height);
        Assert.Equal(800 * 480 * 4, img.Rgba.Length);

        var (hdr, expected) = TestPngDecoder.Decode(MenuScreenPath);
        Assert.Equal(800, hdr.Width);
        Assert.Equal(480, hdr.Height);

        // Named pixels first, so a failure says where; then the whole buffer.
        foreach (var (x, y) in new[] { (0, 0), (400, 240), (799, 479), (600, 250) })
        {
            int i = (y * 800 + x) * 4;
            var want = new Colour(expected[i], expected[i + 1], expected[i + 2], expected[i + 3]);
            Assert.Equal(want, img.GetPixel(x, y));
        }
        Assert.True(expected.AsSpan().SequenceEqual(img.Rgba),
            $"StbImages and the test decoder differ (PNG bit depth {hdr.BitDepth}, colour type {hdr.ColourType}, interlace {hdr.Interlace}).");
    }

    [Fact]
    public void DynamicTextureCountsVersions()
    {
        var tex = new AssetTextures(AppContext.BaseDirectory).CreateDynamic("dyn", 2, 1);
        Assert.Equal(8, tex.Pixels.Length);
        Assert.Equal(0, tex.Version);
        tex.SetPixels(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        Assert.Equal(1, tex.Version);
        Assert.Equal(5, tex.Pixels[4]);
        Assert.Throws<ArgumentException>(() => tex.SetPixels(new byte[3]));
    }
}
