using System.Numerics;
using XnaDemos.Demos.CarHandling;
using XnaDemos.Framework;

namespace XnaDemos.Tests.CarHandling;

public class TrackMaskTests
{
    [Theory]
    [InlineData(0, 0, 0, 1)]     // tarmac, obj_TrackMask.cs:37-41
    [InlineData(50, 100, 0, 2)]  // grass, obj_TrackMask.cs:42-46
    [InlineData(255, 255, 0, 3)] // sand/gravel, obj_TrackMask.cs:47-51
    public void RealMaskPixelsOfEachColourMapToTheirSurface(int r, int g, int b, int expected)
    {
        var image = new StbImages(AppContext.BaseDirectory).LoadPixels("CarPhysicsFarseer/track_texture_flat");
        Assert.Equal(2048, image.Width);
        Assert.Equal(2048, image.Height);
        var mask = new TrackMask(image);

        var want = new Colour((byte)r, (byte)g, (byte)b, 255);
        int found = -1;
        for (int i = 0; i < image.Width * image.Height; i++)
        {
            if (image.GetPixel(i % image.Width, i / image.Width) == want) { found = i; break; }
        }
        Assert.True(found >= 0, $"no pixel of colour {want} in track_texture_flat");
        Assert.Equal(expected, mask.Surface(found % image.Width, found / image.Width));
    }

    [Fact]
    public void OutsideTheImageIsZero()
    {
        var mask = new TrackMask(new StbImages(AppContext.BaseDirectory).LoadPixels("CarPhysicsFarseer/track_texture_flat"));
        Assert.Equal(0, mask.Surface(-1, 0));
        Assert.Equal(0, mask.Surface(0, -1));
        Assert.Equal(0, mask.Surface(2048, 5));
        Assert.Equal(0, mask.Surface(5, 2048));
    }

    [Fact]
    public void SyntheticPixelsMapExactlyIncludingAlpha()
    {
        // 6x1: tarmac, grass, sand, other colour, tarmac with alpha 254, near-grass.
        var rgba = new byte[]
        {
            0, 0, 0, 255,
            50, 100, 0, 255,
            255, 255, 0, 255,
            10, 20, 30, 255,
            0, 0, 0, 254,
            50, 101, 0, 255,
        };
        var mask = new TrackMask(new Image(6, 1, rgba));
        Assert.Equal(1, mask.Surface(0, 0));
        Assert.Equal(2, mask.Surface(1, 0));
        Assert.Equal(3, mask.Surface(2, 0));
        Assert.Equal(0, mask.Surface(3, 0));
        Assert.Equal(0, mask.Surface(4, 0));
        Assert.Equal(0, mask.Surface(5, 0));
        Assert.Equal(0, mask.Surface(6, 0));
    }

    [Fact]
    public void WheelOffsetsAreTheSpriteWheelsScaled()
    {
        // Game1.cs:137-145: (186.5, 9.5) - (120, 45) = (66.5, -35.5) for FL, times 0.22.
        Assert.Equal(new Vector2(66.5f, -35.5f) * 0.22f, TrackMask.WheelOffsetsTrackPixels[0]);
        Assert.Equal(new Vector2(66.5f, 35.5f) * 0.22f, TrackMask.WheelOffsetsTrackPixels[1]);
        Assert.Equal(new Vector2(-86.5f, -35.5f) * 0.22f, TrackMask.WheelOffsetsTrackPixels[2]);
        Assert.Equal(new Vector2(-86.5f, 35.5f) * 0.22f, TrackMask.WheelOffsetsTrackPixels[3]);
    }

    [Fact]
    public void SurfaceUnderTyresReadsEachWheelPixel()
    {
        // 100x100 all sand, with the FL wheel's pixel set to grass for a car at (50,50), rotation 0.
        const int size = 100;
        var rgba = new byte[size * size * 4];
        for (int i = 0; i < size * size; i++)
        {
            rgba[i * 4] = 255; rgba[i * 4 + 1] = 255; rgba[i * 4 + 2] = 0; rgba[i * 4 + 3] = 255;
        }
        Vector2 car = new(50f, 50f);
        Vector2 fl = car + TrackMask.WheelOffsetsTrackPixels[0];
        int flIndex = ((int)fl.Y * size + (int)fl.X) * 4;
        rgba[flIndex] = 50; rgba[flIndex + 1] = 100; rgba[flIndex + 2] = 0;

        var mask = new TrackMask(new Image(size, size, rgba));
        var surfaces = new short[4];
        mask.SurfaceUnderTyres(car, 0f, surfaces);
        Assert.Equal(new short[] { 2, 3, 3, 3 }, surfaces);

        // Off the image every wheel reads 0 (Car.cs:247-250).
        mask.SurfaceUnderTyres(new Vector2(-500f, -500f), 0f, surfaces);
        Assert.Equal(new short[] { 0, 0, 0, 0 }, surfaces);
    }
}
