using System.Drawing;
using System.Numerics;
using XnaDemos.Demos.Toys.Ripple;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Toys;

public class RippleTests
{
    private static readonly Size Virtual = new(800, 480);
    private const float Dt = 1f / 30f;
    private const int W = 240;
    private const int H = 136;

    /// <summary>Per-step damping factor of the original: value -= value / 64 (Game1.cs:370).</summary>
    private const double D = 63.0 / 64.0;

    private sealed class Rig
    {
        public RippleDemo Demo { get; } = new();
        public FakeInputSource Source { get; } = new();
        private readonly InputTracker _tracker = new();
        private readonly LetterboxRect _box = Letterbox.Compute(800, 480, 800, 480);

        public Rig(int seed = 1)
        {
            Demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
                new FakeSound(), new Random(seed), Virtual));
        }

        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Demo.Update(Dt, _tracker.Step(Source, _box, Virtual));
        }

        public DrawRecorder Draw()
        {
            var rec = new DrawRecorder();
            Demo.Draw(rec);
            return rec;
        }
    }

    private static RippleSim Disturbed(out int centre)
    {
        var sim = new RippleSim(W, H, 0f);
        centre = 68 * W + 120;
        sim.Current[centre] = 1f;
        return sim;
    }

    /// <summary>
    /// The scheme's own discrete wave energy. The update is h' = d (S h - h_prev) with S = neighbour
    /// sum / 2 (symmetric; edges stay 0). For it, |h|^2 + d |h_prev|^2 - d &lt;h, S h_prev&gt; is
    /// positive and shrinks by exactly d = 63/64 per update (undamped it would be conserved).
    /// Plain sum of squares is not used: it swings between the two buffers and can rise for a while.
    /// </summary>
    private static double Energy(RippleSim sim)
    {
        var cur = sim.Current;
        var prev = sim.Previous;
        double sumCur = 0, sumPrev = 0, cross = 0;
        for (int i = 0; i < cur.Length; i++)
        {
            sumCur += (double)cur[i] * cur[i];
            sumPrev += (double)prev[i] * prev[i];
        }
        for (int j = 1; j < H - 1; j++)
        {
            for (int i = 1; i < W - 1; i++)
            {
                int k = j * W + i;
                double sPrev = ((double)prev[k - 1] + prev[k + 1] + prev[k - W] + prev[k + W]) / 2.0;
                cross += cur[k] * sPrev;
            }
        }
        return sumCur + D * sumPrev - D * cross;
    }

    [Fact]
    public void PortedConstantsMatchTheOriginal()
    {
        Assert.Equal(240, RippleDemo.GridWidth);      // Game1.cs:39
        Assert.Equal(136, RippleDemo.GridHeight);     // Game1.cs:40
        Assert.Equal(0.0f, RippleDemo.BaseHeight);    // Game1.cs:58
        Assert.Equal(0.9f, RippleDemo.TouchHeight);   // Game1.cs:59
        Assert.Equal(1.5f, RippleDemo.MaxHeight);     // Game1.cs:61
        Assert.Equal(-1.0f, RippleDemo.MinHeight);    // Game1.cs:62
        Assert.Equal(40, RippleDemo.RainChance);      // Game1.cs:137
        Assert.Equal(100, RippleDemo.RainChanceOutOf);
        Assert.Equal(2.0f, RippleSim.NeighbourDivisor);  // Game1.cs:368
        Assert.Equal(64.0f, RippleSim.DampingDivisor);   // Game1.cs:370
    }

    [Fact]
    public void A3_DisturbanceSpreadsToItsNeighbours()
    {
        var sim = Disturbed(out int c);
        sim.UpdateRipple();
        Assert.NotEqual(0f, sim.Current[c - 1]);
        Assert.NotEqual(0f, sim.Current[c + 1]);
        Assert.NotEqual(0f, sim.Current[c - W]);
        Assert.NotEqual(0f, sim.Current[c + W]);
        // (sum of neighbours)/2 - previous, then less 1/64: 0.5 * 63/64.
        Assert.Equal(0.5f - 0.5f / 64f, sim.Current[c + 1]);

        // The front moves one cell per step: after k steps (120+k, 68) is non-zero, the next is not.
        for (int k = 2; k <= 20; k++)
        {
            sim.UpdateRipple();
            Assert.NotEqual(0f, sim.Current[c + k]);
            Assert.Equal(0f, sim.Current[c + k + 1]);
        }
    }

    [Fact]
    public void EdgeCellsAreNeverWritten()
    {
        var sim = new RippleSim(W, H, 0f);
        sim.Current[1 * W + 1] = 1f;   // next to the corner
        for (int n = 0; n < 10; n++) sim.UpdateRipple();
        for (int i = 0; i < W; i++)
        {
            Assert.Equal(0f, sim.Current[i]);
            Assert.Equal(0f, sim.Current[(H - 1) * W + i]);
        }
        for (int j = 0; j < H; j++)
        {
            Assert.Equal(0f, sim.Current[j * W]);
            Assert.Equal(0f, sim.Current[j * W + W - 1]);
        }
    }

    [Fact]
    public void A3_FieldEnergyFallsEveryStepToNearZero()
    {
        var sim = Disturbed(out _);
        sim.UpdateRipple();
        double first = Energy(sim);
        Assert.True(first > 0.5, $"first-step energy {first}");

        double prev = first;
        double at150 = 0, at200 = 0, at300 = 0;
        for (int step = 2; step <= 300; step++)
        {
            sim.UpdateRipple();
            double e = Energy(sim);
            // Strictly smaller every step (so also on every 30-step sample), by the original's 63/64.
            Assert.True(e < prev, $"energy rose at step {step}: {prev} -> {e}");
            Assert.InRange(e / prev, D - 1e-4, D + 1e-4);
            prev = e;
            if (step == 150) at150 = e;
            if (step == 200) at200 = e;
            if (step == 300) at300 = e;
        }

        // Exactly d^(n-1) of the first-step value: 9.6% at step 150 (5 s), 4.4% at step 200
        // (6.7 s; it crosses 5% at step 192), 0.9% at step 300 (10 s).
        Assert.InRange(at150 / first, 0.090, 0.101);
        Assert.True(at200 < 0.05 * first, $"step 200: {at200 / first:P2} of the first step");
        Assert.True(at300 < 0.01 * first, $"step 300: {at300 / first:P2} of the first step");
    }

    [Fact]
    public void ColourMapMatchesTheOriginal()
    {
        // Game1.cs:418-423 with max 1.5, min -1.0.
        Assert.Equal(new Colour(0, 0, 255, 255), RippleSim.ConvertNumberToRGB(-2f, 1.5f, -1.0f));
        Assert.Equal(new Colour(255, 255, 255, 255), RippleSim.ConvertNumberToRGB(2f, 1.5f, -1.0f));
        Assert.Equal(new Colour(0, 100, 255, 255), RippleSim.ConvertNumberToRGB(0.25f, 1.5f, -1.0f));
        Assert.Equal(new Colour(0, 0, 255, 255), RippleSim.ConvertNumberToRGB(-1.0f, 1.5f, -1.0f));
        Assert.Equal(new Colour(0, 200, 255, 255), RippleSim.ConvertNumberToRGB(1.5f, 1.5f, -1.0f));
    }

    [Fact]
    public void A3_EachStepUploadsTheWholeGridToTheDynamicTexture()
    {
        var rig = new Rig();
        var tex = rig.Demo.Texture;
        Assert.NotNull(tex);
        Assert.Equal("ripple", tex!.Name);
        Assert.Equal(240, tex.Width);
        Assert.Equal(136, tex.Height);
        Assert.Equal(0, tex.Version);

        rig.Steps(1);
        Assert.Equal(240 * 136 * 4, tex.Pixels.Length);
        Assert.Equal(1, tex.Version);
        rig.Steps(4);
        Assert.Equal(5, tex.Version);

        // Every pixel is the colour map of its cell, alpha 255.
        var cur = rig.Demo.Sim.Current;
        for (int i = 0; i < cur.Length; i++)
        {
            var c = RippleSim.ConvertNumberToRGB(cur[i], 1.5f, -1.0f);
            Assert.Equal(c.R, tex.Pixels[i * 4]);
            Assert.Equal(c.G, tex.Pixels[i * 4 + 1]);
            Assert.Equal(c.B, tex.Pixels[i * 4 + 2]);
            Assert.Equal(255, tex.Pixels[i * 4 + 3]);
        }
    }

    [Fact]
    public void MousePressRaisesTheOriginalsDiamond()
    {
        var rig = new Rig();
        rig.Source.MousePosition = new Vector2(400, 240);   // (int)(400/800*240), (int)(240/480*136) = (120, 68)
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(1);

        var b = rig.Demo.Sim.Current;
        int c = 68 * W + 120;
        // Game1.cs:203-216 (x+2 is written twice there and x-2 never).
        foreach (int k in new[] { c, c + 1, c - 1, c + W, c - W, c - 2 * W, c - W - 1, c - W + 1, c + 2, c + W - 1, c + W + 1, c + 2 * W })
            Assert.Equal(0.9f, b[k]);
        Assert.NotEqual(0.9f, b[c - 2]);
    }

    [Fact]
    public void HeldStillMouseOnlyDisturbsOnPressButDraggingDoes()
    {
        var rig = new Rig();
        rig.Source.MousePosition = new Vector2(400, 240);
        rig.Source.MouseButtons.Add(MouseButton.Left);
        rig.Steps(1);
        rig.Steps(1);   // held, not moved: no new touch, the ripple moves on
        int c = 68 * W + 120;
        Assert.NotEqual(0.9f, rig.Demo.Sim.Current[c]);

        rig.Source.MousePosition = new Vector2(500, 300);   // drag: (150, 85)
        rig.Steps(1);
        Assert.Equal(0.9f, rig.Demo.Sim.Current[85 * W + 150]);
    }

    [Fact]
    public void RainComesFromTheSeededContextRandom()
    {
        var a = new Rig(7);
        var b = new Rig(7);
        a.Steps(30);
        b.Steps(30);
        Assert.Equal(a.Demo.Sim.Current, b.Demo.Sim.Current);
        Assert.Contains(a.Demo.Sim.Current, v => v != 0f);
    }

    [Fact]
    public void DrawsTheGridOverTheScreenAndOneControlsLine()
    {
        var rig = new Rig();
        rig.Steps(1);
        var rec = rig.Draw();

        var bg = Assert.IsType<TrianglesCommand>(rec.Commands[0]);
        Assert.Null(bg.Texture);
        Assert.Equal(Colour.CornflowerBlue, bg.Vertices[0].Colour);

        var grid = Assert.Single(rec.Commands.OfType<TrianglesCommand>(), t => t.Texture != null);
        Assert.Same(rig.Demo.Texture, grid.Texture);
        Assert.Equal(new Vector2(0, 0), grid.Vertices[0].Position);
        Assert.Equal(new Vector2(800, 480), grid.Vertices[2].Position);

        var text = Assert.Single(rec.Commands.OfType<TextCommand>());
        Assert.Equal(RippleDemo.ControlsLine, text.Text);
        Assert.All(text.Text, ch => Assert.InRange(ch, ' ', '~'));
        Assert.True(text.Position.Y > 480 - 40, "controls line is at the bottom");
    }
}
