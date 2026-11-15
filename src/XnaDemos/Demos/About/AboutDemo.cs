using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.About;

/// <summary>
/// A scrolling text page: what is in the collection (README "What's in it"), what is kept as
/// source only, and where it came from. Up/Down or the mouse wheel scroll, clamped.
/// </summary>
[Demo("about", "About", DemoSections.Demos, 1000, 2026, "What is in the collection and what was left out.", 1280, 720, 60)]
public sealed class AboutDemo : IDemo
{
    public const float LineHeight = 30f;
    public const float TopMargin = 40f;
    public const float BottomMargin = 40f;
    /// <summary>Pixels per step while Up/Down is held (300 px/s at 60 Hz).</summary>
    public const float KeyScrollPerStep = 5f;
    /// <summary>Pixels per wheel notch.</summary>
    public const float WheelScrollPerNotch = 3 * LineHeight;

    public static readonly IReadOnlyList<string> Lines = new[]
    {
        "# About XNA Demos",
        "",
        "Small XNA 3.x and 4.0 projects from 2009-12, gathered into one launcher.",
        "",
        "# Demos",
        "GrappleGranny - WP7 XNA 4.0 physics puzzler, 2011",
        "PhonoJack - XNA 3.1 platformer on Ape2D, 2010 (Ape2D itself left out)",
        "BeatPlatformer - Beat Experimental Platformer Engine, 2010",
        "Shmup - PhonoShmup tunnel toy, 2010",
        "GoodOleGolf - WP7 side-on golf, 2011",
        "Drag Sim - CarSim, from DragSimFirstTest, 2009",
        "Car Handling - CarPhysicsFarseer, a top-down car on Farseer 3.3",
        "",
        "# Toys",
        "VerletRope, Fast2DRipple, DemoDash - small effects",
        "",
        "# Dan's corner",
        "PokaPlaya, Snake, DansCardGames - made for and with Dan",
        "",
        "# Kept as source only",
        "CarPhysicsTest - the car model's prototype; can't turn",
        "TotrSkillTreeCreator - WinForms editor with only placeholder data",
        "",
        "Ported from XNA to Yak2D in 2026",
        "",
        "Up/Down or the mouse wheel to scroll, Esc for the menu.",
    };

    private Size _size = new(1280, 720);

    public float Scroll { get; private set; }

    public float MaxScroll => Math.Max(0f, TopMargin + Lines.Count * LineHeight + BottomMargin - _size.Height);

    public bool WantsExit => false;

    public void Load(DemoContext ctx)
    {
        _size = ctx.VirtualSize;
        Scroll = 0f;
    }

    public void Update(float dt, InputFrame input)
    {
        float s = Scroll;
        if (input.IsDown(Key.Up)) s -= KeyScrollPerStep;
        if (input.IsDown(Key.Down)) s += KeyScrollPerStep;
        // Wheel away from the user scrolls up, as in a browser.
        s -= input.WheelDelta * WheelScrollPerNotch;
        Scroll = Math.Clamp(s, 0f, MaxScroll);
    }

    public void Draw(IDraw2D d)
    {
        d.Begin(Matrix3x2.CreateTranslation(0f, -Scroll));
        d.Rect(new RectangleF(0, Scroll, _size.Width, _size.Height), Colour.FromBytes(10, 12, 20));
        float y = TopMargin;
        foreach (var line in Lines)
        {
            if (line.StartsWith("# ", StringComparison.Ordinal))
                d.Text(line[2..], new Vector2(80f, y), Colour.CornflowerBlue, 26f);
            else if (line.Length > 0)
                d.Text(line, new Vector2(100f, y + 2f), Colour.White, 20f);
            y += LineHeight;
        }
        d.End();
    }

    public void Unload() { }
}
