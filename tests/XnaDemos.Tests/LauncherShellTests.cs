using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

/// <summary>Un-attributed (so the registry ignores it); the shell gets it through hand-made DemoInfos.</summary>
public sealed class ShellFakeDemo : IDemo
{
    public int LoadCount { get; private set; }
    public int UpdateCount { get; private set; }
    public int UnloadCount { get; private set; }
    public bool WantsExit { get; set; }
    public DemoContext? Context { get; private set; }

    public void Load(DemoContext ctx)
    {
        LoadCount++;
        Context = ctx;
    }

    public void Update(float dt, InputFrame input) => UpdateCount++;
    public void Draw(IDraw2D d) => d.Rect(new RectangleF(0, 0, 10, 10), Colour.Red);
    public void Unload() => UnloadCount++;
}

public class LauncherShellTests
{
    private const float Step = 1f / 60f;

    private static DemoInfo Info(string id, int order) =>
        new(typeof(ShellFakeDemo), new DemoAttribute(id, "Title " + id, DemoSections.Demos, order, 2010, "blurb " + id, 800, 480, 60));

    private static (LauncherShell Shell, FakeSound Sound, FakeInputSource Input, List<DemoInfo> Infos) Make()
    {
        var infos = new List<DemoInfo> { Info("zero", 1), Info("one", 2), Info("two", 3) };
        var sound = new FakeSound();
        var textures = new AssetTextures(AppContext.BaseDirectory);
        var images = new StbImages(AppContext.BaseDirectory);
        var shell = new LauncherShell(infos,
            (info, size) => new DemoContext(textures, images, sound, new Random(1), size), sound);
        return (shell, sound, new FakeInputSource(), infos);
    }

    /// <summary>One frame of exactly one fixed step with these keys held.</summary>
    private static void Press(LauncherShell shell, FakeInputSource input, params Key[] keys)
    {
        input.Keys.Clear();
        foreach (var k in keys) input.Keys.Add(k);
        Assert.Equal(1, shell.Tick(Step, input, 1280, 720));
    }

    [Fact]
    public void StartsInMenuOnFirstEntry()
    {
        var (shell, _, _, _) = Make();
        Assert.Equal(ShellState.Menu, shell.State);
        Assert.Equal(0, shell.SelectedIndex);
        Assert.Null(shell.CurrentDemo);
        Assert.Equal(new Size(1280, 720), shell.CurrentVirtualSize);
    }

    [Fact]
    public void DownThenEnterLaunchesEntryOne()
    {
        var (shell, _, input, infos) = Make();
        Press(shell, input, Key.Down);
        Assert.Equal(1, shell.SelectedIndex);
        Press(shell, input);
        Press(shell, input, Key.Enter);

        Assert.Equal(ShellState.Running, shell.State);
        Assert.Same(infos[1], shell.CurrentInfo);
        var demo = Assert.IsType<ShellFakeDemo>(shell.CurrentDemo);
        Assert.Equal(1, demo.LoadCount);
        Assert.Equal(new Size(800, 480), demo.Context!.VirtualSize);
        Assert.Equal(new Size(800, 480), shell.CurrentVirtualSize);

        // Enter still held: the demo runs, and nothing re-launches.
        Press(shell, input, Key.Enter);
        Assert.Equal(1, demo.UpdateCount);
        Assert.Same(demo, shell.CurrentDemo);
    }

    [Fact]
    public void EscapeInDemoUnloadsStopsSoundAndReturnsToMenu()
    {
        var (shell, sound, input, _) = Make();
        Press(shell, input, Key.Down);
        Press(shell, input, Key.Enter);
        var demo = Assert.IsType<ShellFakeDemo>(shell.CurrentDemo);
        Press(shell, input);

        Press(shell, input, Key.Escape);

        Assert.Equal(ShellState.Menu, shell.State);
        Assert.Null(shell.CurrentDemo);
        Assert.Equal(1, demo.UnloadCount);
        Assert.Equal(1, sound.StopAllCount);
        Assert.False(shell.QuitRequested);
        Assert.Equal(1, shell.SelectedIndex);

        // Escape still held on the menu is not a new press: no quit.
        Press(shell, input, Key.Escape);
        Assert.False(shell.QuitRequested);
    }

    [Fact]
    public void WantsExitAlsoReturnsToMenu()
    {
        var (shell, sound, input, _) = Make();
        Press(shell, input, Key.Enter);
        var demo = Assert.IsType<ShellFakeDemo>(shell.CurrentDemo);
        demo.WantsExit = true;
        Press(shell, input);

        Assert.Equal(ShellState.Menu, shell.State);
        Assert.Equal(1, demo.UnloadCount);
        Assert.Equal(1, sound.StopAllCount);
    }

    [Fact]
    public void EscapeOnMenuRequestsQuit()
    {
        var (shell, _, input, _) = Make();
        Press(shell, input, Key.Escape);
        Assert.True(shell.QuitRequested);
        Assert.Equal(ShellState.Menu, shell.State);
    }

    [Fact]
    public void SelectionClampsAtBothEnds()
    {
        var (shell, _, input, _) = Make();
        Press(shell, input, Key.Up);
        Assert.Equal(0, shell.SelectedIndex);

        for (int i = 0; i < 5; i++)
        {
            Press(shell, input, Key.Down);
            Press(shell, input);
        }
        Assert.Equal(2, shell.SelectedIndex);
        Press(shell, input, Key.Down);
        Assert.Equal(2, shell.SelectedIndex);
    }

    [Fact]
    public void MouseHoverSelectsAndClickLaunches()
    {
        var (shell, _, input, infos) = Make();
        var row = shell.Rows.Single(r => r.Index == 2).Rect;
        var centre = new Vector2(row.Left + row.Width / 2, row.Top + row.Height / 2);

        input.MousePosition = Vector2.Zero;
        shell.Tick(Step, input, 1280, 720);
        input.MousePosition = centre;
        shell.Tick(Step, input, 1280, 720);
        Assert.Equal(2, shell.SelectedIndex);

        input.MouseButtons.Add(MouseButton.Left);
        shell.Tick(Step, input, 1280, 720);
        Assert.Same(infos[2], shell.CurrentInfo);
    }

    [Fact]
    public void F11PressRequestsFullscreenToggle()
    {
        var (shell, _, input, _) = Make();
        Press(shell, input, Key.F11);
        Assert.True(shell.FullscreenToggleRequested);
        shell.AcknowledgeFullscreenToggle();
        Assert.False(shell.FullscreenToggleRequested);
    }

    [Fact]
    public void MenuDrawsTitleSectionsEntriesAsciiOnly()
    {
        var infos = new List<DemoInfo>
        {
            new(typeof(ShellFakeDemo), new DemoAttribute("d", "Dan Game", DemoSections.DansCorner, 1, 2012, "for Dan", 800, 480, 60)),
            new(typeof(ShellFakeDemo), new DemoAttribute("t", "A Toy", DemoSections.Toys, 1, 2010, "ripples", 800, 480, 60)),
            new(typeof(ShellFakeDemo), new DemoAttribute("m", "Main Demo", DemoSections.Demos, 1, 2011, "café blurb", 800, 480, 60)),
        };
        var shell = new LauncherShell(infos, (i, s) => throw new InvalidOperationException(), new FakeSound());
        var rec = new DrawRecorder();
        shell.Draw(rec);

        var texts = rec.Commands.OfType<TextCommand>().Select(t => t.Text).ToList();
        Assert.Contains("XNA Demos 2009-12", texts);
        int demos = texts.IndexOf("Demos"), toys = texts.IndexOf("Toys"), dan = texts.IndexOf("Dan's early member berries");
        Assert.True(demos >= 0 && demos < toys && toys < dan, string.Join(" | ", texts));
        Assert.DoesNotContain(texts, t => t.Contains("made for and with Dan", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(texts, t => t.Contains("Dan's corner", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Main Demo", texts);
        Assert.Contains("2011", texts);
        Assert.Contains("caf? blurb", texts);
        Assert.All(texts, t => Assert.All(t, c => Assert.InRange(c, ' ', '~')));

        // Display order follows the sections, whatever order the list came in.
        Assert.Equal(new[] { "m", "t", "d" }, shell.Entries.Select(e => e.Id).ToArray());
    }

    private const float BlurbX = LauncherShell.RowLeft + 420f; // the blurb column
    private const float RightEdge = LauncherShell.RowLeft + LauncherShell.RowWidth; // title rule ends at 1200

    private static List<TextCommand> DrawBlurbs(IReadOnlyList<DemoInfo> infos, DrawRecorder rec)
    {
        var shell = new LauncherShell(infos, (i, s) => throw new InvalidOperationException(), new FakeSound());
        shell.Draw(rec);
        return rec.Commands.OfType<TextCommand>().Where(t => t.Position.X == BlurbX).ToList();
    }

    [Fact]
    public void LongBlurbIsCutAtAWordWithEllipsisInsideRightEdge()
    {
        string blurb = string.Concat(Enumerable.Repeat("abcd ", 60)).TrimEnd() + "x";
        Assert.Equal(300, blurb.Length);
        var infos = new List<DemoInfo>
        {
            new(typeof(ShellFakeDemo), new DemoAttribute("long", "Long", DemoSections.Demos, 1, 2010, blurb, 1280, 720, 60)),
        };
        var rec = new DrawRecorder();
        var t = Assert.Single(DrawBlurbs(infos, rec));

        Assert.Equal(1200f, RightEdge);
        Assert.True(t.Position.X + rec.MeasureText(t.Text, t.Size).X <= RightEdge, t.Text);
        Assert.EndsWith("...", t.Text);
        Assert.EndsWith("abcd...", t.Text); // cut at a word boundary, not mid-word
        Assert.StartsWith(t.Text[..^3], blurb);
        Assert.DoesNotContain("?", t.Text);
    }

    [Fact]
    public void ShortBlurbIsDrawnUnchanged()
    {
        var infos = new List<DemoInfo>
        {
            new(typeof(ShellFakeDemo), new DemoAttribute("short", "Short", DemoSections.Demos, 1, 2010, "a short blurb", 1280, 720, 60)),
        };
        var t = Assert.Single(DrawBlurbs(infos, new DrawRecorder()));
        Assert.Equal("a short blurb", t.Text);
    }

    [Fact]
    public void RegisteredBlurbsFitAndShmupCreditsMistaMerlin()
    {
        var demos = DemoRegistry.Discover(typeof(LauncherShell).Assembly);
        var rec = new DrawRecorder();
        var blurbs = DrawBlurbs(demos, rec);

        Assert.Equal(demos.Count, blurbs.Count);
        Assert.All(blurbs, t => Assert.True(t.Position.X + rec.MeasureText(t.Text, t.Size).X <= RightEdge, t.Text));
        Assert.Contains("PhonoShmup prototype, with MistaMerlin", blurbs.Select(t => t.Text));
    }
}
