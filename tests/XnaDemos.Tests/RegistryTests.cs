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

// Test-assembly fakes sit in Toys and Dan's early member berries.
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
    public void AppListsTwelveDemosWithoutAboutOrDemoDash()
    {
        // What --list prints: About and DEMO Dash are legacy only and not in the launcher.
        var ids = DemoRegistry.Discover(typeof(LauncherShell).Assembly).Select(d => d.Id).ToList();
        Assert.Equal(12, ids.Count);
        Assert.DoesNotContain("about", ids);
        Assert.DoesNotContain("demo-dash", ids);
    }

    [Fact]
    public void AppListsPhonoJackFirstInTheDemosSection()
    {
        // --list order within Demos: PhonoJack above Grapple Granny (operator, 2026-11-28), the rest as before.
        var ids = DemoRegistry.Discover(typeof(LauncherShell).Assembly)
            .Where(d => d.Attribute.Section == DemoSections.Demos)
            .Select(d => d.Id)
            .ToList();
        Assert.Equal(new[] { "phonojack", "grapple-granny", "beat-platformer", "good-ole-golf", "drag-sim", "car-handling" }, ids);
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
        // Declared B, Dan, A: Toys (order 1, 2) come before Dan's early member berries.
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
        Assert.Equal(new[] { "Demos", "Toys", "Dan's early member berries" }, DemoSections.All.ToArray());
    }
}
