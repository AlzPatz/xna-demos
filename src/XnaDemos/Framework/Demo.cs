using System.Drawing;
using System.Reflection;

namespace XnaDemos.Framework;

/// <summary>
/// One demo in the launcher. The shell creates it with its public parameterless constructor,
/// calls <see cref="Load"/> once, then <see cref="Update"/> once per fixed step and <see cref="Draw"/>
/// once per frame, and <see cref="Unload"/> when it exits (Escape is handled by the shell).
/// </summary>
public interface IDemo
{
    void Load(DemoContext ctx);
    void Update(float dt, InputFrame input);
    void Draw(IDraw2D d);
    /// <summary>True when the demo wants to go back to the menu (the shell then calls Unload).</summary>
    bool WantsExit { get; }
    void Unload();
}

/// <summary>What a demo gets at Load: textures, CPU images, sound, a seeded RNG and its virtual size.</summary>
public sealed record DemoContext(ITextures Textures, IImages Images, ISound Sound, Random Random, Size VirtualSize);

/// <summary>The launcher's section names, in menu order.</summary>
public static class DemoSections
{
    public const string Demos = "Demos";
    public const string Toys = "Toys";
    public const string DansCorner = "Dan's early member berries";

    public static readonly IReadOnlyList<string> All = new[] { Demos, Toys, DansCorner };

    /// <summary>Menu position of a section; unknown sections sort after the known ones.</summary>
    public static int IndexOf(string section)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i] == section) return i;
        return All.Count;
    }
}

/// <summary>
/// Marks an <see cref="IDemo"/> for the launcher. width/height = the demo's virtual resolution;
/// stepHz = its fixed step (30 or 60; 0 = one step per frame with dt clamped to 0.1 s).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class DemoAttribute : Attribute
{
    public DemoAttribute(string id, string title, string section, int order, int year, string blurb,
                         int width, int height, int stepHz)
    {
        Id = id;
        Title = title;
        Section = section;
        Order = order;
        Year = year;
        Blurb = blurb;
        Width = width;
        Height = height;
        StepHz = stepHz;
    }

    public string Id { get; }
    public string Title { get; }
    public string Section { get; }
    public int Order { get; }
    public int Year { get; }
    public string Blurb { get; }
    public int Width { get; }
    public int Height { get; }
    public int StepHz { get; }

    /// <summary>Host loads this demo's textures with the Point sampler (pixel art) instead of Linear.</summary>
    public bool PointSampling { get; set; }

    /// <summary>
    /// The demo's controls, one per line, each like "Arrows / A D: move", printable ASCII only.
    /// The shell shows them under the launcher blurb and in the H overlay, and adds the H and Esc
    /// lines itself (<see cref="DemoControls.Lines"/>).
    /// </summary>
    public string[] Controls { get; set; } = Array.Empty<string>();

    /// <summary>The corner for the shell's "H: controls" hint, chosen to stay clear of the demo's HUD.</summary>
    public ScreenCorner HintCorner { get; set; } = ScreenCorner.BottomRight;
}

public enum ScreenCorner { TopLeft, TopRight, BottomLeft, BottomRight }

/// <summary>The controls list the shell shows for a demo.</summary>
public static class DemoControls
{
    public const string HelpLine = "H: show or hide this list";
    /// <summary>Always the last line: Escape is the shell's.</summary>
    public const string EscapeLine = "Esc: back to launcher";
    public const string Hint = "H: controls";

    /// <summary>The demo's own lines, then <see cref="HelpLine"/> and <see cref="EscapeLine"/>.</summary>
    public static IReadOnlyList<string> Lines(DemoAttribute attribute)
    {
        var lines = new List<string>(attribute.Controls) { HelpLine, EscapeLine };
        return lines;
    }
}

/// <summary>A discovered demo: its type and attribute.</summary>
public sealed record DemoInfo(Type Type, DemoAttribute Attribute)
{
    public string Id => Attribute.Id;
    public Size VirtualSize => new(Attribute.Width, Attribute.Height);
}

public static class DemoRegistry
{
    /// <summary>
    /// Every non-abstract <see cref="IDemo"/> class in <paramref name="assembly"/> with a
    /// <see cref="DemoAttribute"/> and a public parameterless constructor, ordered by section
    /// (Demos, Toys, Dan's early member berries), then order, then id.
    /// </summary>
    public static IReadOnlyList<DemoInfo> Discover(Assembly assembly)
    {
        var found = new List<DemoInfo>();
        foreach (var t in assembly.GetTypes())
        {
            if (!t.IsClass || t.IsAbstract || !typeof(IDemo).IsAssignableFrom(t)) continue;
            if (t.GetConstructor(Type.EmptyTypes) == null) continue;
            var attr = t.GetCustomAttribute<DemoAttribute>(inherit: false);
            if (attr == null) continue;
            found.Add(new DemoInfo(t, attr));
        }

        return found
            .OrderBy(d => DemoSections.IndexOf(d.Attribute.Section))
            .ThenBy(d => d.Attribute.Order)
            .ThenBy(d => d.Attribute.Id, StringComparer.Ordinal)
            .ToList();
    }
}
