using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Tests;

public class DemoControlsTests
{
    private const float Step = 1f / 60f;

    [Fact]
    public void EveryRegisteredDemoHasAnAsciiControlsList()
    {
        var demos = DemoRegistry.Discover(typeof(LauncherShell).Assembly);
        Assert.Equal(12, demos.Count);
        Assert.All(demos, d =>
        {
            Assert.NotEmpty(d.Attribute.Controls);
            Assert.All(d.Attribute.Controls, line =>
            {
                Assert.False(string.IsNullOrWhiteSpace(line), d.Id);
                Assert.Contains(":", line);
                Assert.All(line, c => Assert.InRange(c, ' ', '~'));
                // Escape and H are the shell's lines.
                Assert.DoesNotContain("Esc", line);
            });
        });
    }

    [Fact]
    public void ShellAddsTheHelpAndEscapeLinesLast()
    {
        var a = new DemoAttribute("x", "X", DemoSections.Demos, 1, 2010, "b", 800, 480, 60) { Controls = new[] { "Arrows / A D: move" } };
        var lines = DemoControls.Lines(a);
        Assert.Equal(new[] { "Arrows / A D: move", DemoControls.HelpLine, "Esc: back to launcher" }, lines);
        Assert.Equal("Esc: back to launcher", lines[^1]);

        var none = new DemoAttribute("y", "Y", DemoSections.Demos, 1, 2010, "b", 800, 480, 60);
        Assert.Empty(none.Controls);
        Assert.Equal(new[] { DemoControls.HelpLine, DemoControls.EscapeLine }, DemoControls.Lines(none));
    }

    private static DemoInfo Info(string id, int order, params string[] controls) =>
        new(typeof(ShellFakeDemo), new DemoAttribute(id, "Title " + id, DemoSections.Demos, order, 2010, "blurb " + id, 800, 480, 60)
        {
            Controls = controls,
        });

    private static (LauncherShell Shell, FakeInputSource Input) Make(params DemoInfo[] infos)
    {
        var sound = new FakeSound();
        var textures = new AssetTextures(AppContext.BaseDirectory);
        var images = new StbImages(AppContext.BaseDirectory);
        var shell = new LauncherShell(infos, (info, size) => new DemoContext(textures, images, sound, new Random(1), size), sound);
        return (shell, new FakeInputSource());
    }

    private static List<TextCommand> Texts(LauncherShell shell)
    {
        var rec = new DrawRecorder();
        shell.Draw(rec);
        return rec.Commands.OfType<TextCommand>().ToList();
    }

    private static void Press(LauncherShell shell, FakeInputSource input, Key key)
    {
        input.Keys.Add(key);
        shell.Tick(Step, input, 1280, 720);
        input.Keys.Remove(key);
        shell.Tick(Step, input, 1280, 720);
    }

    [Fact]
    public void LauncherShowsTheSelectedDemosControlsUnderItsRow()
    {
        var (shell, input) = Make(Info("a", 1, "A key: alpha"), Info("b", 2, "B key: beta", "C key: gamma"));
        var texts = Texts(shell);
        Assert.Contains(texts, t => t.Text == "A key: alpha");
        Assert.DoesNotContain(texts, t => t.Text == "B key: beta");
        var esc = Assert.Single(texts, t => t.Text == DemoControls.EscapeLine);

        // Under the selected row's blurb, in the blurb column and size.
        var row = shell.Rows.Single(r => r.Index == 0).Rect;
        var alpha = texts.Single(t => t.Text == "A key: alpha");
        Assert.True(alpha.Position.Y >= row.Bottom, $"{alpha.Position.Y} vs row bottom {row.Bottom}");
        Assert.True(alpha.Position.X >= LauncherShell.RowLeft + 420f);
        Assert.Equal(16f, alpha.Size);
        Assert.True(esc.Position.Y > alpha.Position.Y);

        Press(shell, input, Key.Down);
        texts = Texts(shell);
        Assert.Contains(texts, t => t.Text == "B key: beta");
        Assert.Contains(texts, t => t.Text == "C key: gamma");
        Assert.DoesNotContain(texts, t => t.Text == "A key: alpha");
    }

    [Fact]
    public void LongControlLinesAreCutWithAnEllipsis()
    {
        string longLine = "K: " + string.Concat(Enumerable.Repeat("word ", 60)).TrimEnd();
        var (shell, _) = Make(Info("a", 1, longLine));
        var rec = new DrawRecorder();
        shell.Draw(rec);
        var t = rec.Commands.OfType<TextCommand>().Single(x => x.Text.StartsWith("K: ", StringComparison.Ordinal));
        Assert.EndsWith("...", t.Text);
        Assert.True(t.Position.X + rec.MeasureText(t.Text, t.Size).X <= LauncherShell.RowLeft + LauncherShell.RowWidth, t.Text);
    }

    [Fact]
    public void LastRowsPanelOpensAboveSoItClearsTheFooter()
    {
        var infos = Enumerable.Range(0, 16).Select(i => Info("d" + i, i, "K: one", "K: two", "K: three", "K: four")).ToArray();
        var (shell, _) = Make(infos);
        var last = shell.Rows[^1];
        var panel = shell.ControlsPanelRect(last.Index);
        Assert.True(panel.Bottom <= last.Rect.Top, $"{panel} vs {last.Rect}");
        Assert.True(panel.Top >= 0);
        var first = shell.ControlsPanelRect(shell.Rows[0].Index);
        Assert.True(first.Top >= shell.Rows[0].Rect.Bottom);
        Assert.True(first.Bottom <= LauncherShell.MenuHeight - 30f);
    }

    [Fact]
    public void AClickOnThePanelLaunchesTheSelectedDemo()
    {
        var (shell, input) = Make(Info("a", 1, "K: one", "K: two"), Info("b", 2), Info("c", 3));
        var panel = shell.ControlsPanelRect(0);
        var inside = new Vector2(panel.Left + 20, panel.Top + panel.Height / 2);
        Assert.True(shell.Rows.Any(r => r.Index != 0 && r.Rect.Contains(inside.X, inside.Y)), "the panel covers another row here");

        input.MousePosition = inside;
        shell.Tick(Step, input, 1280, 720);
        shell.Tick(Step, input, 1280, 720);   // resting: no hover move
        Assert.Equal(0, shell.SelectedIndex);
        input.MouseButtons.Add(MouseButton.Left);
        shell.Tick(Step, input, 1280, 720);
        Assert.Equal("a", shell.CurrentInfo!.Id);
    }

    [Fact]
    public void HTogglesTheOverlayAndTheDemoKeepsRunning()
    {
        var (shell, input) = Make(Info("a", 1, "A key: alpha"));
        Press(shell, input, Key.Enter);
        Assert.Equal(ShellState.Running, shell.State);
        var demo = Assert.IsType<ShellFakeDemo>(shell.CurrentDemo);
        Assert.False(shell.ControlsOverlayVisible);
        Assert.DoesNotContain(Texts(shell), t => t.Text == "A key: alpha");

        int updates = demo.UpdateCount;
        Press(shell, input, Key.H);
        Assert.True(shell.ControlsOverlayVisible);
        Assert.Equal(updates + 2, demo.UpdateCount);   // the demo still steps (and still sees H)
        var texts = Texts(shell);
        Assert.Contains(texts, t => t.Text == "A key: alpha");
        Assert.Contains(texts, t => t.Text == DemoControls.HelpLine);
        Assert.Equal(DemoControls.EscapeLine, texts[^1].Text);

        // Semi-transparent backing over the demo's canvas, drawn after the demo.
        var rec = new DrawRecorder();
        shell.Draw(rec);
        var demoRect = rec.Commands.OfType<TrianglesCommand>().First();
        Assert.Equal(Colour.Red, demoRect.Vertices[0].Colour);
        var backing = rec.Commands.OfType<TrianglesCommand>().Skip(1).First(c => c.Texture == null);
        Assert.InRange(backing.Vertices[0].Colour.A, (byte)1, (byte)254);
        Assert.All(rec.Commands.OfType<TextCommand>(), t => Assert.True(t.Position.X >= 0 && t.Position.X < 800 && t.Position.Y >= 0 && t.Position.Y < 480));

        Press(shell, input, Key.H);
        Assert.False(shell.ControlsOverlayVisible);
        Assert.DoesNotContain(Texts(shell), t => t.Text == "A key: alpha");
    }

    [Fact]
    public void OverlayStartsHiddenOnEveryLaunch()
    {
        var (shell, input) = Make(Info("a", 1, "A key: alpha"));
        Press(shell, input, Key.Enter);
        Press(shell, input, Key.H);
        Assert.True(shell.ControlsOverlayVisible);
        Press(shell, input, Key.Escape);
        Assert.Equal(ShellState.Menu, shell.State);
        Press(shell, input, Key.Enter);
        Assert.Equal(ShellState.Running, shell.State);
        Assert.False(shell.ControlsOverlayVisible);
    }

    [Fact]
    public void HintShowsForTheFirstFourSeconds()
    {
        var (shell, input) = Make(Info("a", 1, "A key: alpha"));
        Assert.DoesNotContain(Texts(shell), t => t.Text == DemoControls.Hint);   // not on the menu
        Press(shell, input, Key.Enter);
        Assert.Contains(Texts(shell), t => t.Text == DemoControls.Hint);

        // 3.9 s in: still there. Steps one at a time so the clock runs exactly 60 per second.
        while (shell.DemoSeconds < 3.9f) shell.Tick(Step, input, 1280, 720);
        Assert.Contains(Texts(shell), t => t.Text == DemoControls.Hint);
        while (shell.DemoSeconds < 4.0f) shell.Tick(Step, input, 1280, 720);
        Assert.DoesNotContain(Texts(shell), t => t.Text == DemoControls.Hint);
        Assert.Equal(LauncherShell.HintSeconds, 4f);
    }

    [Theory]
    [InlineData(ScreenCorner.TopLeft)]
    [InlineData(ScreenCorner.TopRight)]
    [InlineData(ScreenCorner.BottomLeft)]
    [InlineData(ScreenCorner.BottomRight)]
    public void HintSitsInTheDemosCorner(ScreenCorner corner)
    {
        var info = new DemoInfo(typeof(ShellFakeDemo),
            new DemoAttribute("a", "A", DemoSections.Demos, 1, 2010, "b", 800, 480, 60) { HintCorner = corner });
        var (shell, input) = Make(info);
        Press(shell, input, Key.Enter);
        var hint = Texts(shell).Single(t => t.Text == DemoControls.Hint);
        bool right = corner is ScreenCorner.TopRight or ScreenCorner.BottomRight;
        bool bottom = corner is ScreenCorner.BottomLeft or ScreenCorner.BottomRight;
        Assert.Equal(right, hint.Position.X > 400);
        Assert.Equal(bottom, hint.Position.Y > 240);
        Assert.True(hint.Size < 20f, "small");
    }

    [Fact]
    public void OverlayTextScalesWithTheCanvas()
    {
        Assert.Equal(16f, LauncherShell.OverlayTextSize(new Size(800, 480)));
        Assert.Equal(24f, LauncherShell.OverlayTextSize(new Size(1280, 720)));
        Assert.Equal(16f, LauncherShell.OverlayTextSize(new Size(480, 800)));
    }
}
