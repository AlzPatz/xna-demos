using XnaDemos.Demos.Toys.DemoDash;
using XnaDemos.Demos.Toys.Ripple;
using XnaDemos.Demos.Toys.VerletRope;
using XnaDemos.Framework;

namespace XnaDemos.Tests.Toys;

public class ToysRegistryTests
{
    [Theory]
    [InlineData("verlet-rope", typeof(VerletRopeDemo), 10, 2011, 480, 800, 30)]
    [InlineData("ripple", typeof(RippleDemo), 20, 2011, 800, 480, 30)]
    [InlineData("demo-dash", typeof(DemoDashDemo), 30, 2010, 800, 600, 60)]
    public void ToyIsDiscoveredWithItsSizeAndRate(string id, Type type, int order, int year, int w, int h, int hz)
    {
        var demos = DemoRegistry.Discover(typeof(VerletRopeDemo).Assembly);
        var info = Assert.Single(demos, d => d.Id == id);
        Assert.Equal(type, info.Type);
        Assert.Equal(DemoSections.Toys, info.Attribute.Section);
        Assert.Equal(order, info.Attribute.Order);
        Assert.Equal(year, info.Attribute.Year);
        Assert.Equal(w, info.Attribute.Width);
        Assert.Equal(h, info.Attribute.Height);
        Assert.Equal(hz, info.Attribute.StepHz);
        Assert.False(info.Attribute.PointSampling);
        Assert.All(info.Attribute.Title, c => Assert.InRange(c, ' ', '~'));
        Assert.All(info.Attribute.Blurb, c => Assert.InRange(c, ' ', '~'));
    }

    [Fact]
    public void ToysAreListedInOrder()
    {
        var ids = DemoRegistry.Discover(typeof(VerletRopeDemo).Assembly)
            .Where(d => d.Attribute.Section == DemoSections.Toys)
            .Select(d => d.Id)
            .ToList();
        Assert.Equal(new[] { "verlet-rope", "ripple", "demo-dash" }, ids.Where(i => i is "verlet-rope" or "ripple" or "demo-dash"));
    }

    [Fact]
    public void ToySourcesStayOffTheHostLibrary()
    {
        var dir = Path.Combine(HostBoundaryTests.RepoRoot(), "src", "XnaDemos", "Demos", "Toys");
        var files = Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories).ToList();
        Assert.True(files.Count >= 6, $"Expected the six toy sources under {dir}, found {files.Count}");
        // The library name is split so this file does not itself contain the patterns it bans.
        const string lib = "Yak" + "2D";
        foreach (var f in files)
        {
            var text = File.ReadAllText(f);
            Assert.DoesNotMatch(@"\busing\s+" + lib + @"\b", text);
            Assert.DoesNotMatch(@"\b" + lib + @"\.[A-Za-z]", text);
            Assert.All(text, c => Assert.True(c == '\n' || c == '\r' || (c >= ' ' && c <= '~'), $"{f}: non-ASCII char {(int)c}"));
        }
    }
}
