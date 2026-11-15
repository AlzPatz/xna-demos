using System.Drawing;
using XnaDemos.Demos.About;
using XnaDemos.Framework;

namespace XnaDemos.Tests.About;

public class AboutDemoTests
{
    private static readonly Size Virtual = new(1280, 720);

    private static AboutDemo Loaded()
    {
        var demo = new AboutDemo();
        demo.Load(new DemoContext(new AssetTextures(AppContext.BaseDirectory), new StbImages(AppContext.BaseDirectory),
            new FakeSound(), new Random(1), Virtual));
        return demo;
    }

    private static List<string> DrawnText(AboutDemo demo)
    {
        var rec = new DrawRecorder();
        demo.Draw(rec);
        return rec.Commands.OfType<TextCommand>().Select(t => t.Text).ToList();
    }

    [Fact]
    public void ListsCollectionLegacyAndPortLine()
    {
        var text = string.Join("\n", DrawnText(Loaded()));
        foreach (var name in new[] { "GrappleGranny", "PhonoJack", "BeatPlatformer", "Shmup", "VerletRope", "Fast2DRipple",
                                     "DemoDash", "GoodOleGolf", "Drag Sim", "Car Handling", "PokaPlaya", "Snake", "DansCardGames",
                                     "Kept as source only", "Ported from XNA to Yak2D in 2026" })
            Assert.Contains(name, text);

        // One line each for the two source-only projects.
        Assert.Single(AboutDemo.Lines, l => l.Contains("CarPhysicsTest", StringComparison.Ordinal));
        Assert.Single(AboutDemo.Lines, l => l.Contains("TotrSkillTreeCreator", StringComparison.Ordinal));
        Assert.All(AboutDemo.Lines, l => Assert.All(l, c => Assert.InRange(c, ' ', '~')));
    }

    [Fact]
    public void ScrollsWithKeysAndWheelAndClamps()
    {
        var demo = Loaded();
        Assert.True(demo.MaxScroll > 0f, "page should be taller than 720 so it scrolls");

        var src = new FakeInputSource();
        var tracker = new InputTracker();
        var box = Letterbox.Compute(1280, 720, 1280, 720);

        src.Keys.Add(Key.Up);
        demo.Update(1f / 60f, tracker.Step(src, box, Virtual));
        Assert.Equal(0f, demo.Scroll);

        src.Keys.Clear();
        src.Keys.Add(Key.Down);
        demo.Update(1f / 60f, tracker.Step(src, box, Virtual));
        Assert.Equal(AboutDemo.KeyScrollPerStep, demo.Scroll);

        src.Keys.Clear();
        src.MouseWheelTotal = -100f; // far towards the user: scroll down past the end
        demo.Update(1f / 60f, tracker.Step(src, box, Virtual));
        Assert.Equal(demo.MaxScroll, demo.Scroll);

        src.MouseWheelTotal = 100f;
        demo.Update(1f / 60f, tracker.Step(src, box, Virtual));
        Assert.Equal(0f, demo.Scroll);
    }
}
