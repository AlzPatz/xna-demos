using System.Drawing;
using System.Numerics;
using XnaDemos.Framework;

namespace XnaDemos.Demos.Shmup;

/// <summary>Button colours, in the original's order. legacy Entities/Button.cs:11-17</summary>
internal enum ShmupColour
{
    Blue,
    Red,
    Green,
    Yellow,
}

/// <summary>
/// Port of legacy/Shmup/PhonoSmush/Entities/Entity.cs: a one-row sprite-sheet animation that moves
/// by its trajectory once per update.
/// </summary>
internal abstract class ShmupEntity
{
    internal Vector2 Position = Vector2.Zero;   // legacy Entity.cs:12
    internal Vector2 Trajectory = Vector2.Zero; // legacy Entity.cs:13
    internal float Speed;                       // legacy Entity.cs:14

    protected ITexture Texture = null!;
    protected int FrameWidth;
    protected int FrameCount;
    protected int FrameDuration = 300; // ms, legacy Entity.cs:21
    private float _frame;              // legacy Entity.cs:17
    private int _animationFrame;       // legacy Entity.cs:20

    /// <summary>legacy Entity.cs:36-39</summary>
    internal int Width => FrameWidth;
    /// <summary>legacy Entity.cs:41-44</summary>
    internal int Height => Texture.Height;
    internal int AnimationFrame => _animationFrame;

    /// <summary>Frames in the sheet = texture width / frame width. legacy Entity.cs:30</summary>
    protected void SetTexture(ITexture texture)
    {
        Texture = texture;
        FrameCount = texture.Width / FrameWidth;
    }

    /// <summary>legacy Entity.cs:53-73; <paramref name="ms"/> is the step in milliseconds.</summary>
    protected void UpdateBase(float ms)
    {
        _frame += ms;
        if (_frame > FrameDuration)
        {
            _frame -= FrameDuration;
            _animationFrame++;
            if (_animationFrame >= FrameCount) _animationFrame = 0;
        }

        Position += Trajectory; // legacy Entity.cs:72
    }

    /// <summary>legacy Entity.cs:75-80</summary>
    internal void Draw(IDraw2D d)
    {
        var source = new RectangleF(FrameWidth * _animationFrame, 0, FrameWidth, Texture.Height);
        d.Sprite(Texture, Position, source, Colour.White, 0.0f, Vector2.Zero, 1.0f, SpriteFlip.None, 1.0f);
    }
}

/// <summary>Port of legacy/Shmup/PhonoSmush/Entities/PhonoJack.cs.</summary>
internal sealed class ShmupPhono : ShmupEntity
{
    /// <summary>legacy PhonoJack.cs:19</summary>
    internal const int FrameWidthPx = 140;
    /// <summary>ms per frame. legacy PhonoJack.cs:20</summary>
    internal const int FrameDurationMs = 120;
    /// <summary>Pixels per update. legacy PhonoJack.cs:21 (and the literal 3.5f at LevelDirector.cs:105, :109)</summary>
    internal const float SpeedPx = 3.5f;

    internal ShmupPhono(ITexture texture)
    {
        FrameWidth = FrameWidthPx;
        FrameDuration = FrameDurationMs;
        Speed = SpeedPx;
        SetTexture(texture);
    }

    /// <summary>legacy PhonoJack.cs:32-37</summary>
    internal void Update(float ms) => UpdateBase(ms);
}

/// <summary>Port of legacy/Shmup/PhonoSmush/Entities/Button.cs.</summary>
internal sealed class ShmupButton : ShmupEntity
{
    /// <summary>legacy Button.cs:27</summary>
    internal const int FrameWidthPx = 50;
    /// <summary>ms per frame. legacy Button.cs:30</summary>
    internal const int FrameDurationMs = 150;

    internal ShmupButton(ShmupColour colour, ITexture texture)
    {
        FrameWidth = FrameWidthPx;
        SetTexture(texture); // frames = texture width / 50, legacy Button.cs:28-29
        FrameDuration = FrameDurationMs;
        ButtonColour = colour;
    }

    internal ShmupColour ButtonColour { get; }

    /// <summary>legacy Button.cs:59-66</summary>
    internal void Update(float ms, float speed)
    {
        // The original moves the button by Trajectory * speed here (Button.cs:62) and then the base
        // update adds Trajectory again (Entity.cs:72), so a (-5, 0) button moves -8.75 px per update.
        // Kept: that double step is the speed the original showed.
        Position += Trajectory * speed;
        UpdateBase(ms);
    }
}

/// <summary>Port of legacy/Shmup/PhonoSmush/ButtonManager.cs: spawns and moves the drifting buttons.</summary>
internal sealed class ShmupButtonManager
{
    /// <summary>legacy ButtonManager.cs:16</summary>
    internal const float Speed = 0.75f;
    /// <summary>First spawn time in ms. legacy ButtonManager.cs:17</summary>
    internal const float FirstSpawnTimeMs = 100f;
    /// <summary>legacy ButtonManager.cs:23</summary>
    internal const int SpawnFactor = 200;
    /// <summary>Spawn x = screen width + 300 + button width. legacy ButtonManager.cs:90</summary>
    internal const int SpawnOffsetX = 300;
    /// <summary>legacy ButtonManager.cs:92</summary>
    internal static readonly Vector2 SpawnTrajectory = new(-5, 0);

    private readonly List<ShmupButton> _buttons = new();
    private readonly ITexture[] _textures; // indexed by ShmupColour, legacy ButtonManager.cs:21, :29
    private readonly Random _random;
    private readonly float _screenWidth;
    private readonly int[] _spawnCounts = new int[4];
    private float _spawnTime = FirstSpawnTimeMs;
    private float _currentTime;            // legacy ButtonManager.cs:19
    private float _rotation;               // legacy ButtonManager.cs:18, :74 (stored, never read)

    // The original reseeds a new Random from the clock or the frame time on every draw
    // (new Random(DateTime.Now.Millisecond) at ButtonManager.cs:86, :91 and LevelDirector.cs:167,
    // new Random(gameTime.ElapsedGameTime.Milliseconds) at ButtonManager.cs:58). Every draw here
    // comes from the demo context's single seeded Random instead.
    internal ShmupButtonManager(ITexture[] texturesByColour, Random random, float screenWidth)
    {
        _textures = texturesByColour;
        _random = random;
        _screenWidth = screenWidth;
    }

    internal IReadOnlyList<ShmupButton> Buttons => _buttons;
    /// <summary>Buttons spawned so far, per colour (index = (int)ShmupColour).</summary>
    internal IReadOnlyList<int> SpawnCounts => _spawnCounts;
    internal float LastMilestoneRotation => _rotation;

    /// <summary>legacy ButtonManager.cs:50-62</summary>
    internal void Update(float ms, float rotation)
    {
        _currentTime += ms;
        if (_spawnTime < _currentTime) // legacy ButtonManager.cs:56
        {
            _spawnTime += SpawnFactor * _random.Next(0, 100); // legacy ButtonManager.cs:58
            SpawnButton(rotation);
        }
        MoveButtons(ms);
    }

    /// <summary>legacy ButtonManager.cs:64-70</summary>
    internal void Draw(IDraw2D d)
    {
        foreach (var button in _buttons) button.Draw(d);
    }

    /// <summary>Every live button takes the new rotation span as its y trajectory. legacy ButtonManager.cs:72-81</summary>
    internal void MileStoneReached(float newRotation)
    {
        _rotation = newRotation;
        foreach (var button in _buttons) button.Trajectory.Y = newRotation;
    }

    /// <summary>legacy ButtonManager.cs:83-94</summary>
    private void SpawnButton(float rotation)
    {
        // Bug fix: the original picked Next(0, 3) (ButtonManager.cs:86). The upper bound is exclusive,
        // so it only ever gave 0-2 and ShmupColour.Yellow (3) never spawned. Next(0, 4) includes it.
        int randomColour = _random.Next(0, 4);
        var button = new ShmupButton((ShmupColour)randomColour, _textures[randomColour]);

        button.Position.X = _screenWidth + SpawnOffsetX + button.Width; // legacy ButtonManager.cs:90
        button.Position.Y = _random.Next(ShmupDemo.BorderTop, ShmupDemo.BorderBottom - _textures[0].Height) - rotation; // legacy ButtonManager.cs:91
        button.Trajectory = SpawnTrajectory; // legacy ButtonManager.cs:92
        _buttons.Add(button);
        _spawnCounts[randomColour]++;
    }

    /// <summary>legacy ButtonManager.cs:96-115</summary>
    private void MoveButtons(float ms)
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            // Expire a button once it has fully left the screen. legacy ButtonManager.cs:102-105
            if (_buttons[i].Position.X < _buttons[i].Width * -1)
                _buttons.RemoveAt(i);

            // legacy ButtonManager.cs:107-111, with a bounds guard: after removing the last button the
            // original's index would be past the end.
            if (_buttons.Count > 0 && i < _buttons.Count)
                _buttons[i].Update(ms, Speed);
        }
    }
}
