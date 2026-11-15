using XnaDemos.Demos.BeatPlatformer;
using XnaDemos.Framework;

namespace XnaDemos.Tests.BeatPlatformer;

public class LevelMaskTests
{
    [Fact]
    public void RealLevelAlphaZeroIsEmptyAndOpaqueGroundIsSolid()
    {
        var image = new StbImages(AppContext.BaseDirectory).LoadPixels("BeatPlatformer/level");
        var mask = LevelMask.FromImage(image);
        Assert.Equal(5120, image.Width);
        Assert.Equal(1440, image.Height);
        Assert.Equal(5120, mask.Width);
        Assert.Equal(1440, mask.Height);

        // Find the ground under the spawn column at test time: the first non-transparent row of x=150.
        const int x = 150;
        int ground = -1;
        for (int y = 0; y < image.Height; y++)
        {
            if (image.GetPixel(x, y).A != 0) { ground = y; break; }
        }
        Assert.True(ground > 0, $"column {x} should start transparent and have ground below; first opaque row = {ground}");

        Assert.Equal((byte)0, image.GetPixel(x, ground - 1).A);
        Assert.True(mask.IsEmpty(x, ground - 1));
        Assert.NotEqual((byte)0, image.GetPixel(x, ground).A);
        Assert.False(mask.IsEmpty(x, ground));
    }

    [Fact]
    public void FromImageUsesAlphaOnly()
    {
        // 3x1: transparent white (what XNA's 0x00FFFFFF meant), opaque black, faint alpha 1.
        var rgba = new byte[]
        {
            255, 255, 255, 0,
            0, 0, 0, 255,
            0, 0, 0, 1,
        };
        var mask = LevelMask.FromImage(new Image(3, 1, rgba));
        Assert.True(mask.IsEmpty(0, 0));
        Assert.False(mask.IsEmpty(1, 0));
        Assert.False(mask.IsEmpty(2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => mask.IsEmpty(3, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => mask.IsEmpty(0, -1));
    }
}
