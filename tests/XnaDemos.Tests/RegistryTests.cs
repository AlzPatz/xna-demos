using XnaDemos.Demos.About;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

public abstract class RegistryFakeBase : IDemo
{
    public bool WantsExit => false;
    public void Load(DemoContext ctx) { }
    public void Update(float dt, InputFrame input) { }
    public void Draw(IDraw2D d) { }
    public void Unload() { }
}

// Test-assembly fakes sit in Toys and Dan's corner so About stays last in Demos.
[Demo("test-toy-b", "Test Toy B", DemoSections.Toys, 2, 2010, "second toy", 800, 480, 60)]
public sealed class RegistryFakeToyB : RegistryFakeBase { }

[Demo("test-dan", "Test Dan", DemoSections.DansCorner, 1, 2012, "dan fake", 800, 480, 30)]
public sealed class RegistryFakeDan : RegistryFakeBase { }

[Demo("test-toy-a", "Test Toy A", DemoSections.Toys, 1, 2010, "first toy", 1280, 720, 0)]
public sealed class RegistryFakeToyA : RegistryFakeBase { }

/// <summary>An IDemo without the attribute: must not be discovered.</summary>
public sealed class RegistryFakeUnattributed : RegistryFakeBase { }

/// <summary>Attributed but abstract: must not be discovered.</summary>
[Demo("test-abstract", "Abstract", DemoSections.Toys, 0, 2010, "abstract", 800, 480, 60)]
public abstract class RegistryFakeAbstract : RegistryFakeBase { }

public class RegistryTests
{
    [Fact]
    public void AboutIsDiscoveredInTheApp()
    {
        var demos = DemoRegistry.Discover(typeof(AboutDemo).Assembly);
        var about = Assert.Single(demos, d => d.Id == "about");
        Assert.Equal(typeof(AboutDemo), about.Type);
        Assert.Equal(DemoSections.Demos, about.Attribute.Section);
        Assert.Equal(1280, about.Attribute.Width);
        Assert.Equal(720, about.Attribute.Height);
        Assert.Equal(60, about.Attribute.StepHz);
    }

    [Fact]
    public void AboutIsLastInDemos()
    {
        var demos = DemoRegistry.Discover(typeof(AboutDemo).Assembly);
        var inDemos = demos.Where(d => d.Attribute.Section == DemoSections.Demos).ToList();
        Assert.Equal("about", inDemos[^1].Id);
    }

    [Fact]
    public void AttributedTestFakeIsFound()
    {
        var demos = DemoRegistry.Discover(typeof(RegistryTests).Assembly);
        Assert.Contains(demos, d => d.Type == typeof(RegistryFakeToyA));
        Assert.Contains(demos, d => d.Type == typeof(RegistryFakeDan));
    }

    [Fact]
    public void UnattributedAndAbstractAreNotFound()
    {
        var demos = DemoRegistry.Discover(typeof(RegistryTests).Assembly);
        Assert.DoesNotContain(demos, d => d.Type == typeof(RegistryFakeUnattributed));
        Assert.DoesNotContain(demos, d => d.Type == typeof(RegistryFakeAbstract));
        Assert.DoesNotContain(demos, d => d.Type == typeof(RegistryFakeBase));
    }

    [Fact]
    public void OrderedBySectionThenOrder()
    {
        var ids = DemoRegistry.Discover(typeof(RegistryTests).Assembly)
            .Where(d => d.Id.StartsWith("test-", StringComparison.Ordinal))
            .Select(d => d.Id)
            .ToList();
        // Declared B, Dan, A: Toys (order 1, 2) come before Dan's corner.
        Assert.Equal(new[] { "test-toy-a", "test-toy-b", "test-dan" }, ids);
    }

    [Fact]
    public void WholeListIsSortedBySectionIndexThenOrder()
    {
        var demos = DemoRegistry.Discover(typeof(RegistryTests).Assembly);
        var keys = demos.Select(d => (DemoSections.IndexOf(d.Attribute.Section), d.Attribute.Order)).ToList();
        Assert.Equal(keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2).ToList(), keys);
    }

    [Fact]
    public void SectionOrderIsDemosToysDansCorner()
    {
        Assert.Equal(new[] { "Demos", "Toys", "Dan's corner" }, DemoSections.All.ToArray());
    }
}
