using System.Drawing;
using System.Numerics;

namespace XnaDemos.Framework;

public enum ShellState
{
    Menu,
    Running,
}

/// <summary>
/// The launcher: Menu &lt;-&gt; Running(demo). Plain C#, driven by <see cref="Tick"/> and drawn
/// through <see cref="IDraw2D"/>, so it runs headless in tests.
/// Menu: Up/Down select (clamped at the first and last entry), mouse hover selects, Enter or left
/// click launches, Escape quits. Running: Escape or <see cref="IDemo.WantsExit"/> calls Unload,
/// then <see cref="ISound.StopAll"/>, and returns to the menu. F11 asks the host for fullscreen.
/// </summary>
public sealed class LauncherShell
{
    public const int MenuWidth = 1280;
    public const int MenuHeight = 720;
    public const int MenuStepHz = 60;
    public const string MenuTitle = "XNA Demos 2009-12";

    // Menu layout, in 1280x720 virtual pixels.
    public const float RowLeft = 80f;
    public const float RowWidth = 1120f;
    public const float RowHeight = 30f;
    private const float TitleY = 24f;
    private const float FirstSectionY = 100f;
    private const float HeadingHeight = 36f;
    private const float SectionGap = 14f;
    private const float BlurbOffset = 420f;
    private const float BlurbSize = 16f;

    private static readonly Colour Background = Colour.FromBytes(16, 20, 32);
    private static readonly Colour Highlight = Colour.FromBytes(40, 60, 110);
    private static readonly Colour HeadingColour = Colour.CornflowerBlue;
    private static readonly Colour Dim = Colour.LightGray;

    private readonly IReadOnlyList<DemoInfo> _entries;
    private readonly Func<DemoInfo, Size, DemoContext> _contextFactory;
    private readonly ISound _sound;
    private readonly InputTracker _tracker = new();
    private readonly FixedStepClock _menuClock = new(MenuStepHz);
    private FixedStepClock _clock;
    private Vector2? _lastMouse;

    public LauncherShell(IReadOnlyList<DemoInfo> demos, Func<DemoInfo, Size, DemoContext> contextFactory, ISound sound)
    {
        // Display order: grouped by section (stable, so each section keeps the given order).
        _entries = demos.OrderBy(d => DemoSections.IndexOf(d.Attribute.Section)).ToList();
        _contextFactory = contextFactory;
        _sound = sound;
        _clock = _menuClock;
        Rows = BuildLayout(_entries, out _lines);
    }

    /// <summary>The menu entries in display order; <see cref="SelectedIndex"/> indexes this list.</summary>
    public IReadOnlyList<DemoInfo> Entries => _entries;

    public ShellState State { get; private set; } = ShellState.Menu;
    public int SelectedIndex { get; private set; }
    public IDemo? CurrentDemo { get; private set; }
    public DemoInfo? CurrentInfo { get; private set; }
    public bool QuitRequested { get; private set; }

    /// <summary>Set on an F11 press; the host toggles fullscreen and calls <see cref="AcknowledgeFullscreenToggle"/>.</summary>
    public bool FullscreenToggleRequested { get; private set; }

    /// <summary>Virtual size of what is showing: 1280x720 for the menu, else the demo's.</summary>
    public Size CurrentVirtualSize => CurrentInfo?.VirtualSize ?? new Size(MenuWidth, MenuHeight);

    /// <summary>dt of one step of the active clock (1/60 s for a variable-step demo in --capture).</summary>
    public float CurrentFixedStepSeconds => _clock.IsVariable ? 1f / 60f : _clock.StepSeconds;

    /// <summary>Clickable menu rows: entry index and rectangle in menu pixels.</summary>
    public IReadOnlyList<(int Index, RectangleF Rect)> Rows { get; }

    private readonly List<(string Text, Vector2 Pos, float Size, Colour Colour)> _lines;

    public void AcknowledgeFullscreenToggle() => FullscreenToggleRequested = false;

    /// <summary>Runs the active clock and one input step per fixed step; returns the steps run.</summary>
    public int Tick(float frameDt, IInputSource source, int windowWidth, int windowHeight)
    {
        var clock = _clock;
        int steps = clock.Advance(frameDt);
        for (int i = 0; i < steps; i++)
        {
            var size = CurrentVirtualSize;
            var box = Letterbox.Compute(windowWidth, windowHeight, size.Width, size.Height);
            var frame = _tracker.Step(source, box, size);
            if (frame.WasPressed(Key.F11)) FullscreenToggleRequested = true;

            if (State == ShellState.Menu) StepMenu(frame);
            else StepDemo(frame, clock.StepSeconds);

            // A launch or return swaps the clock: the rest of this frame's time belongs to the old one.
            if (!ReferenceEquals(clock, _clock) || QuitRequested) return i + 1;
        }
        return steps;
    }

    /// <summary>Launches the entry with this id (for --demo); false if there is none.</summary>
    public bool TryLaunch(string id)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].Id == id)
            {
                Launch(i);
                return true;
            }
        }
        return false;
    }

    public void Launch(int index)
    {
        if (index < 0 || index >= _entries.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (State == ShellState.Running) ExitDemo();

        var info = _entries[index];
        SelectedIndex = index;
        var demo = (IDemo)Activator.CreateInstance(info.Type)!;
        demo.Load(_contextFactory(info, info.VirtualSize));
        CurrentDemo = demo;
        CurrentInfo = info;
        State = ShellState.Running;
        _clock = new FixedStepClock(info.Attribute.StepHz);
        _lastMouse = null;
    }

    public void Draw(IDraw2D d)
    {
        if (State == ShellState.Running && CurrentDemo != null)
        {
            CurrentDemo.Draw(d);
            return;
        }
        DrawMenu(d);
    }

    private void StepMenu(InputFrame frame)
    {
        if (frame.WasPressed(Key.Escape))
        {
            QuitRequested = true;
            return;
        }

        if (_entries.Count == 0) return;

        if (frame.WasPressed(Key.Up)) SelectedIndex = Math.Max(0, SelectedIndex - 1);
        if (frame.WasPressed(Key.Down)) SelectedIndex = Math.Min(_entries.Count - 1, SelectedIndex + 1);

        // Hover selects only when the mouse moves, so a resting pointer doesn't fight the keys.
        var mouse = frame.MousePosition;
        bool moved = _lastMouse is Vector2 last && last != mouse;
        _lastMouse = mouse;
        int hovered = RowAt(mouse);
        if (moved && hovered >= 0) SelectedIndex = hovered;

        if (frame.WasPressed(MouseButton.Left) && hovered >= 0) Launch(hovered);
        else if (frame.WasPressed(Key.Enter)) Launch(SelectedIndex);
    }

    private void StepDemo(InputFrame frame, float dt)
    {
        if (CurrentDemo == null) return;
        if (frame.WasPressed(Key.Escape))
        {
            ExitDemo();
            return;
        }
        CurrentDemo.Update(dt, frame);
        if (CurrentDemo.WantsExit) ExitDemo();
    }

    private void ExitDemo()
    {
        CurrentDemo?.Unload();
        _sound.StopAll();
        CurrentDemo = null;
        CurrentInfo = null;
        State = ShellState.Menu;
        _clock = _menuClock;
        _lastMouse = null;
    }

    private int RowAt(Vector2 p)
    {
        foreach (var (index, rect) in Rows)
        {
            if (p.X >= rect.Left && p.X < rect.Right && p.Y >= rect.Top && p.Y < rect.Bottom) return index;
        }
        return -1;
    }

    private static List<(int, RectangleF)> BuildLayout(IReadOnlyList<DemoInfo> entries,
        out List<(string Text, Vector2 Pos, float Size, Colour Colour)> lines)
    {
        var rows = new List<(int, RectangleF)>();
        lines = new List<(string, Vector2, float, Colour)>();

        var sections = DemoSections.All.ToList();
        foreach (var e in entries)
        {
            if (!sections.Contains(e.Attribute.Section)) sections.Add(e.Attribute.Section);
        }

        float y = FirstSectionY;
        foreach (var section in sections)
        {
            lines.Add((section, new Vector2(RowLeft, y), 26f, HeadingColour));
            y += HeadingHeight;

            bool any = false;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Attribute.Section != section) continue;
                rows.Add((i, new RectangleF(RowLeft, y, RowWidth, RowHeight)));
                y += RowHeight;
                any = true;
            }
            if (!any)
            {
                lines.Add(("(nothing here yet)", new Vector2(RowLeft + 20f, y + 4f), 16f, Dim));
                y += RowHeight;
            }
            y += SectionGap;
        }
        return rows;
    }

    private void DrawMenu(IDraw2D d)
    {
        d.Begin(Matrix3x2.Identity);
        d.Rect(new RectangleF(0, 0, MenuWidth, MenuHeight), Background);
        d.Text(MenuTitle, new Vector2(MenuWidth / 2f, TitleY), Colour.White, 40f, TextAlign.Centre);
        d.Line(new Vector2(RowLeft, 80f), new Vector2(RowLeft + RowWidth, 80f), 2f, HeadingColour);

        foreach (var (text, pos, size, colour) in _lines)
            d.Text(text, pos, colour, size);

        foreach (var (index, rect) in Rows)
        {
            var a = _entries[index].Attribute;
            if (index == SelectedIndex)
            {
                d.Rect(rect, Highlight);
                d.RectOutline(rect, Colour.CornflowerBlue, 2f);
            }
            float ty = rect.Top + 5f;
            d.Text(a.Title, new Vector2(rect.Left + 20f, ty), Colour.White, 20f);
            d.Text(a.Year.ToString(System.Globalization.CultureInfo.InvariantCulture), new Vector2(rect.Left + 340f, ty), Colour.Yellow, 20f);
            float bx = rect.Left + BlurbOffset;
            d.Text(FitText(d, a.Blurb, BlurbSize, RowLeft + RowWidth - bx), new Vector2(bx, ty + 2f), Dim, BlurbSize);
        }

        d.Text("Up/Down or mouse to choose, Enter or click to start, Esc to quit, F11 fullscreen",
            new Vector2(MenuWidth / 2f, MenuHeight - 30f), Dim, 16f, TextAlign.Centre);
        d.End();
    }

    /// <summary>
    /// <paramref name="text"/> if it measures within <paramref name="maxWidth"/>; else the longest
    /// word-boundary prefix that fits with "..." appended (a character cut if no word fits).
    /// </summary>
    internal static string FitText(IDraw2D d, string text, float size, float maxWidth)
    {
        if (d.MeasureText(text, size).X <= maxWidth) return text;
        const string Ellipsis = "...";

        for (int cut = text.LastIndexOf(' '); cut > 0; cut = text.LastIndexOf(' ', cut - 1))
        {
            string candidate = text[..cut].TrimEnd() + Ellipsis;
            if (candidate.Length > Ellipsis.Length && d.MeasureText(candidate, size).X <= maxWidth) return candidate;
        }

        for (int len = text.Length - 1; len > 0; len--)
        {
            string candidate = text[..len].TrimEnd() + Ellipsis;
            if (d.MeasureText(candidate, size).X <= maxWidth) return candidate;
        }
        return Ellipsis;
    }
}
