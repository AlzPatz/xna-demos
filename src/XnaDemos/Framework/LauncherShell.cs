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
///
/// Controls (<see cref="DemoControls"/>): the selected entry's controls show in a panel under its
/// blurb. In a demo, H toggles a semi-transparent overlay of the controls drawn over the demo's
/// canvas (hidden at launch; the demo keeps running and still gets every key), and an
/// "H: controls" hint shows in the demo's <see cref="DemoAttribute.HintCorner"/> for its first
/// <see cref="HintSeconds"/> seconds.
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

    // The controls panel under the selected entry's blurb.
    private const float PanelLineHeight = 20f;
    private const float PanelPad = 6f;
    private const float PanelTextIndent = 10f;
    private const float FooterTop = MenuHeight - 36f;

    /// <summary>How long the "H: controls" hint shows after a demo starts, seconds.</summary>
    public const float HintSeconds = 4f;
    /// <summary>The key that toggles the in-demo controls overlay.</summary>
    public const Key ControlsKey = Key.H;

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

    /// <summary>The in-demo controls overlay (H); hidden at every launch.</summary>
    public bool ControlsOverlayVisible { get; private set; }

    /// <summary>Seconds of steps the running demo has had (drives the hint).</summary>
    public float DemoSeconds { get; private set; }

    /// <summary>True while the "H: controls" hint shows.</summary>
    public bool HintVisible => State == ShellState.Running && DemoSeconds < HintSeconds;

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
        ControlsOverlayVisible = false;
        DemoSeconds = 0f;
    }

    public void Draw(IDraw2D d)
    {
        if (State == ShellState.Running && CurrentDemo != null)
        {
            CurrentDemo.Draw(d);
            DrawDemoControls(d);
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

        // A click on the controls panel launches the entry it belongs to, not a row hidden under it.
        if (frame.WasPressed(MouseButton.Left) && ControlsPanelRect(SelectedIndex).Contains(mouse.X, mouse.Y))
            hovered = SelectedIndex;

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
        if (frame.WasPressed(ControlsKey)) ControlsOverlayVisible = !ControlsOverlayVisible;
        DemoSeconds += dt;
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

        DrawControlsPanel(d);

        d.Text("Up/Down or mouse to choose, Enter or click to start, Esc to quit, F11 fullscreen",
            new Vector2(MenuWidth / 2f, MenuHeight - 30f), Dim, 16f, TextAlign.Centre);
        d.End();
    }

    /// <summary>
    /// Where the selected entry's controls panel goes: in the blurb column, just under its row, or
    /// just above it when it would run into the footer. Empty when nothing is selectable.
    /// </summary>
    internal RectangleF ControlsPanelRect(int index)
    {
        if (_entries.Count == 0) return RectangleF.Empty;
        RectangleF row = default;
        bool found = false;
        foreach (var (i, rect) in Rows)
        {
            if (i != index) continue;
            row = rect;
            found = true;
            break;
        }
        if (!found) return RectangleF.Empty;

        int lines = DemoControls.Lines(_entries[index].Attribute).Count;
        float x = RowLeft + BlurbOffset;
        float w = RowLeft + RowWidth - x;
        float h = lines * PanelLineHeight + 2 * PanelPad;
        float y = row.Bottom + 2f;
        if (y + h > FooterTop) y = Math.Max(0f, row.Top - 2f - h);
        return new RectangleF(x, y, w, h);
    }

    /// <summary>The selected entry's controls, in the blurb style, under its blurb.</summary>
    private void DrawControlsPanel(IDraw2D d)
    {
        if (_entries.Count == 0) return;
        var panel = ControlsPanelRect(SelectedIndex);
        if (panel.IsEmpty) return;

        d.Rect(panel, Background);
        d.RectOutline(panel, Highlight, 2f);
        float tx = panel.Left + PanelTextIndent;
        float maxWidth = panel.Right - PanelTextIndent - tx;
        float y = panel.Top + PanelPad;
        foreach (var line in DemoControls.Lines(_entries[SelectedIndex].Attribute))
        {
            d.Text(FitText(d, line, BlurbSize, maxWidth), new Vector2(tx, y), Dim, BlurbSize);
            y += PanelLineHeight;
        }
    }

    /// <summary>Overlay text size for a demo canvas: 16 px per 480 px of its shorter side.</summary>
    internal static float OverlayTextSize(Size canvas) => 16f * Math.Min(canvas.Width, canvas.Height) / 480f;

    /// <summary>The H overlay and the start-up hint, over the running demo's canvas.</summary>
    private void DrawDemoControls(IDraw2D d)
    {
        if (CurrentInfo == null || (!ControlsOverlayVisible && !HintVisible)) return;
        var size = CurrentInfo.VirtualSize;
        float s = OverlayTextSize(size);

        d.Begin(Matrix3x2.Identity);
        if (ControlsOverlayVisible)
        {
            var lines = DemoControls.Lines(CurrentInfo.Attribute);
            float lineH = s * 1.3f;
            float margin = s;
            float w = size.Width - 2 * margin;
            float h = (lines.Count + 1.5f) * lineH + 2 * margin;
            if (h > size.Height - 2 * margin) h = size.Height - 2 * margin;
            var box = new RectangleF(margin, (size.Height - h) / 2f, w, h);
            d.Rect(box, new Colour(0, 0, 0, 190));
            d.RectOutline(box, Colour.CornflowerBlue, Math.Max(1f, s / 8f));

            float tx = box.Left + margin;
            float maxWidth = box.Right - margin - tx;
            float y = box.Top + margin;
            d.Text(FitText(d, CurrentInfo.Attribute.Title + " controls", s, maxWidth), new Vector2(tx, y), Colour.CornflowerBlue, s);
            y += lineH * 1.5f;
            foreach (var line in lines)
            {
                if (y + lineH > box.Bottom) break;
                d.Text(FitText(d, line, s, maxWidth), new Vector2(tx, y), Colour.White, s);
                y += lineH;
            }
        }
        else
        {
            DrawHint(d, size, CurrentInfo.Attribute.HintCorner, s * 0.9f);
        }
        d.End();
    }

    private static void DrawHint(IDraw2D d, Size canvas, ScreenCorner corner, float size)
    {
        var text = DemoControls.Hint;
        var m = d.MeasureText(text, size);
        float pad = size * 0.4f;
        float margin = size * 0.5f;
        float w = m.X + 2 * pad, h = size + 2 * pad;
        bool right = corner is ScreenCorner.TopRight or ScreenCorner.BottomRight;
        bool bottom = corner is ScreenCorner.BottomLeft or ScreenCorner.BottomRight;
        float x = right ? canvas.Width - margin - w : margin;
        float y = bottom ? canvas.Height - margin - h : margin;
        d.Rect(new RectangleF(x, y, w, h), new Colour(0, 0, 0, 150));
        d.Text(text, new Vector2(x + pad, y + pad), Colour.White, size);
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
