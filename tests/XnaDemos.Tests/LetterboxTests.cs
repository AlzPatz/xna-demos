using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

public class LetterboxTests
{
    // Worked by hand: scale = min(winW/virtW, winH/virtH), size = round(virt * scale) (ties to even),
    // offset = (win - size) / 2 (integer division).
    [Theory]
    // 1280x720 window, 800x480 virtual: scale min(1.6, 1.5) = 1.5 -> 1200x720, bars 40 left/right.
    [InlineData(1280, 720, 800, 480, 40, 0, 1200, 720)]
    // 1280x720 window, 1280x720 virtual: scale 1, fills the window.
    [InlineData(1280, 720, 1280, 720, 0, 0, 1280, 720)]
    // 1000x1000 window, 800x480 virtual: scale min(1.25, 2.083) = 1.25 -> 1000x600, bars 200 top/bottom.
    [InlineData(1000, 1000, 800, 480, 0, 200, 1000, 600)]
    // 1000x1000 window, 1280x720 virtual: scale min(0.78125, 1.389) = 0.78125 -> 1000x562.5,
    // which rounds to even 562; y = (1000 - 562) / 2 = 219.
    [InlineData(1000, 1000, 1280, 720, 0, 219, 1000, 562)]
    public void RectMatchesHandWorkedValues(int winW, int winH, int vw, int vh, int x, int y, int w, int h)
    {
        Assert.Equal(new LetterboxRect(x, y, w, h), Letterbox.Compute(winW, winH, vw, vh));
    }

    [Theory]
    [InlineData(1280, 720, 800, 480)]
    [InlineData(1280, 720, 1280, 720)]
    [InlineData(1000, 1000, 800, 480)]
    [InlineData(1000, 1000, 1280, 720)]
    public void CornersAndCentreMapToVirtualCornersAndCentre(int winW, int winH, int vw, int vh)
    {
        var r = Letterbox.Compute(winW, winH, vw, vh);
        var size = new Size(vw, vh);

        var tl = Letterbox.WindowToVirtual(new Vector2(r.X, r.Y), r, size);
        var br = Letterbox.WindowToVirtual(new Vector2(r.X + r.Width, r.Y + r.Height), r, size);
        var c = Letterbox.WindowToVirtual(new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f), r, size);

        Assert.Equal(0f, tl.X, 3);
        Assert.Equal(0f, tl.Y, 3);
        Assert.Equal(vw, br.X, 3);
        Assert.Equal(vh, br.Y, 3);
        Assert.Equal(vw / 2f, c.X, 3);
        Assert.Equal(vh / 2f, c.Y, 3);
    }

    [Fact]
    public void HandWorkedMousePoints()
    {
        // 1000x1000 window, 800x480 virtual, rect (0,200,1000,600): window (500,500) -> (400,240);
        // window (250,350) -> (250*0.8, 150*0.8) = (200,120).
        var r = Letterbox.Compute(1000, 1000, 800, 480);
        var p = Letterbox.WindowToVirtual(new Vector2(250, 350), r, new Size(800, 480));
        Assert.Equal(200f, p.X, 3);
        Assert.Equal(120f, p.Y, 3);

        // 1280x720 window, 800x480 virtual, rect (40,0,1200,720): window (40,0) -> (0,0);
        // window (1240,720) -> (800,480); a point in the left bar maps to negative x.
        var r2 = Letterbox.Compute(1280, 720, 800, 480);
        var bar = Letterbox.WindowToVirtual(new Vector2(10, 360), r2, new Size(800, 480));
        Assert.Equal(-20f, bar.X, 3);
        Assert.Equal(240f, bar.Y, 3);
    }

    [Fact]
    public void ZeroWindowGivesEmptyRect() => Assert.Equal(new LetterboxRect(0, 0, 0, 0), Letterbox.Compute(0, 720, 800, 480));
}
