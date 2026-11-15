namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// A Flamer's fireball: Projectile.cs with the one projectile type ProjectileLoader.cs:66 defines.
///
/// Fireballs deal no damage. In the original nothing does: Projectile.cs never tests the player
/// (its only collision test is against the world mask, :176-261) and nothing reads its "active"
/// flag to hurt anyone. This port keeps it that way: fireballs are visual only, they pass through
/// PhonoJack, and no code here or in the demo checks a fireball against the player.
///
/// Speeds are px per ms, applied per update with the update's float milliseconds, capped at 50
/// (Projectile.cs:148-150). Collision goes through a ReturnCollisionPoint-style lookup (the demo
/// passes <see cref="PhonoJackTileMask.Raw"/>). A fireball is removed (Alive false) after its
/// dying frames once it hits a mask pixel, or as soon as it is more than 500 px outside the view
/// (:307-314). There is no time limit in the original.
/// </summary>
public sealed class PhonoJackProjectile
{
    // ---- ProjectileLoader.cs:66: new ProjectileProperties(0.08f, 0.0f, 11, 125, 55, 25, 4,3,4,0,22, -6, 3, 25, 20) ----
    /// <summary>px/ms, times the firing direction (ProjectileLoader.cs:66, :75).</summary>
    public const float XSpeed = 0.08f;
    /// <summary>px/ms. ProjectileLoader.cs:66.</summary>
    public const float YSpeed = 0.0f;
    /// <summary>Frames on the strip. ProjectileLoader.cs:66.</summary>
    public const int NumberOfFrames = 11;
    /// <summary>ms between frames. ProjectileLoader.cs:66.</summary>
    public const int MsBetweenFrames = 125;
    /// <summary>Frame size. ProjectileLoader.cs:66 (the Fireball_55x25 strip).</summary>
    public const int FrameWidth = 55, FrameHeight = 25;
    /// <summary>First frame of the looping flight sequence. ProjectileLoader.cs:66.</summary>
    public const int RepeatSequenceStartFrame = 4;
    /// <summary>ProjectileLoader.cs:66.</summary>
    public const int LengthOfRepeatSequence = 3;
    /// <summary>ProjectileLoader.cs:66. Passed to Projectile but never read there (see <see cref="NumberOfFinalFrames"/>).</summary>
    public const int NumberOfDyingFrames = 4;
    /// <summary>
    /// Projectile.cs:94 sets numoffinalframes from the repeat length (3), not the dying frames (4).
    /// Ported as the original ran: the burst starts at frame 11 - 3 = 8.
    /// </summary>
    public const int NumberOfFinalFrames = LengthOfRepeatSequence;
    /// <summary>Hit probe offsets from the centre: left / right in x, top / bottom in y. ProjectileLoader.cs:66.</summary>
    public const int HitLeft = 0, HitRight = 22, HitTop = -6, HitBottom = 3;
    /// <summary>Spawn offset from the Flamer's centre; x times the direction (ProjectileLoader.cs:66, :76).</summary>
    public const int StartXOffset = 25, StartYOffset = 20;

    // ---- Projectile.cs ----
    /// <summary>px outside the view before the fireball is destroyed. Projectile.cs:33.</summary>
    public const int UpdateBuffer = 500;
    /// <summary>px outside the view before it stops drawing. Projectile.cs:34.</summary>
    public const int DrawBuffer = 100;
    /// <summary>Largest update in ms. Projectile.cs:150.</summary>
    public const float MaxFrameTime = 50.0f;
    /// <summary>"CLEAR" (Projectile.cs:16).</summary>
    public const uint ClearValue = 16777215;
    /// <summary>"NULL" (Projectile.cs:17): off the world grid.</summary>
    public const uint NullValue = 1;
    /// <summary>The engine view the culling uses (Parent.engine.ResolutionX/Y, Projectile.cs:307-308).</summary>
    public const int ViewWidth = PhonoJackDemo.ScreenWidth, ViewHeight = PhonoJackDemo.ScreenHeight;

    /// <summary>Origin (55 / 2, 25 / 2) = (27, 12) by int division (Projectile.cs:101).</summary>
    public const int OriginX = FrameWidth / 2, OriginY = FrameHeight / 2;

    /// <summary>"Content/CharacterSprites/Flamer/Fireball_55x25" (ProjectileLoader.cs:70; MANIFEST sprites table).</summary>
    public const string Asset = "PhonoJack/sprites/flamer/Fireball_55x25";

    private readonly Func<float, float, uint> _collision;

    private float _worldX, _worldY, _xSpeed, _ySpeed;
    private float _screenX, _screenY;
    private float _frameTime;
    private bool _alive = true;    // Projectile.cs:20
    private bool _active = true;   // Projectile.cs:21
    private bool _update;          // Projectile.cs:36 starts false
    private bool _onScreen;        // Projectile.cs:37
    // Projectile.cs:52: an unset enum field is its first value, LEFT, until the first moving update.
    private bool _dirLeft = true;
    private int _currentFrame;     // Projectile.cs:99
    private float _animationFrameCount; // Projectile.cs:64
    private float _rotation;       // Projectile.cs:66

    /// <summary>
    /// AddProjectile (ProjectileLoader.cs:73-86) and the Projectile constructor (Projectile.cs:78-107).
    /// </summary>
    /// <param name="collisionPoint">ReturnCollisionPoint(x, y): 1 off the grid, else the packed mask value.</param>
    /// <param name="fromX">The firing Flamer's world x.</param>
    /// <param name="fromY">The firing Flamer's world y.</param>
    /// <param name="direction">-1 to fire left, 1 to fire right.</param>
    public PhonoJackProjectile(Func<float, float, uint> collisionPoint, float fromX, float fromY, int direction)
    {
        _collision = collisionPoint;
        _xSpeed = direction * XSpeed;               // ProjectileLoader.cs:75
        _ySpeed = YSpeed;
        _worldX = fromX + direction * StartXOffset; // ProjectileLoader.cs:76, Projectile.cs:82
        _worldY = fromY + StartYOffset;             // Projectile.cs:83
    }

    /// <summary>Centre in world pixels.</summary>
    public float WorldX => _worldX;
    public float WorldY => _worldY;
    /// <summary>Last computed screen point (world minus camera).</summary>
    public float ScreenX => _screenX;
    public float ScreenY => _screenY;
    /// <summary>px/ms.</summary>
    public float CurrentXSpeed => _xSpeed;
    public float CurrentYSpeed => _ySpeed;
    /// <summary>False once it should be removed (Projectile.cs:333).</summary>
    public bool Alive => _alive;
    /// <summary>False once it has hit the world and is playing its burst (Projectile.cs:334).</summary>
    public bool Active => _active;
    /// <summary>Drawn this frame (within 100 px of the view).</summary>
    public bool OnScreen => _onScreen;
    /// <summary>Source frame on the strip.</summary>
    public int Frame => _currentFrame;
    /// <summary>Radians: 0, or -PI/2 / +PI/2 after a top / bottom hit (Projectile.cs:228, :246).</summary>
    public float Rotation => _rotation;
    /// <summary>Drawn mirrored when heading left (Projectile.cs:122).</summary>
    public bool FacingLeft => _dirLeft;

    /// <summary>Projectile.Update (Projectile.cs:142-172).</summary>
    public void Update(float dt, int cameraLeft, int cameraTop)
    {
        if (_update)
        {
            _frameTime = Math.Min(dt * 1000f, MaxFrameTime); // :148-150

            if (_active) // :153-157
            {
                if (_xSpeed > 0.0f) _dirLeft = false;
                else if (_xSpeed < 0.0f) _dirLeft = true;
            }

            _worldX += _xSpeed * _frameTime; // :163-164
            _worldY += _ySpeed * _frameTime;

            CheckForCollision();
            UpdateAnimation();
        }

        CalculateScreenPosition(cameraLeft, cameraTop);
    }

    /// <summary>
    /// CheckforCollision (Projectile.cs:176-261): left, right, top, bottom probes in that order,
    /// the first one on anything that is neither NULL nor CLEAR (so sticky green counts) bursts it.
    /// The probes are not bounds-checked in the original; the lookup returns NULL off the grid.
    /// </summary>
    private void CheckForCollision()
    {
        if (!_active) return;

        if (Hits(_worldX + HitLeft, _worldY)) Burst(dirLeft: true, 0.0f);                          // :184-199
        else if (Hits(_worldX + HitRight, _worldY)) Burst(dirLeft: false, 0.0f);                   // :202-217
        else if (Hits(_worldX, _worldY + HitTop)) Burst(dirLeft: false, -(float)(Math.PI / 2.0));  // :220-235
        else if (Hits(_worldX, _worldY + HitBottom)) Burst(dirLeft: false, +(float)(Math.PI / 2.0)); // :238-253
    }

    private bool Hits(float x, float y)
    {
        uint c = _collision(x, y);
        return c != NullValue && c != ClearValue;
    }

    private void Burst(bool dirLeft, float rotation)
    {
        _dirLeft = dirLeft;
        _rotation = rotation;
        _xSpeed = 0.0f;
        _ySpeed = 0.0f;
        _active = false;
        _currentFrame = NumberOfFrames - NumberOfFinalFrames; // 8
        _animationFrameCount = 0.0f;
    }

    /// <summary>UpdateAnimation (Projectile.cs:265-295).</summary>
    private void UpdateAnimation()
    {
        _animationFrameCount += _frameTime;
        if (_animationFrameCount > MsBetweenFrames)
        {
            _animationFrameCount = 0.0f;
            _currentFrame++;
            if (_active)
            {
                // :274-277 flight: frames 0..6, then loop 4, 5, 6
                if (_currentFrame >= NumberOfFrames - NumberOfFinalFrames - 1) _currentFrame = RepeatSequenceStartFrame;
            }
            else if (_currentFrame >= NumberOfFrames)
            {
                // :288-292 burst finished
                _currentFrame--;
                _alive = false;
            }
        }
    }

    /// <summary>
    /// CalculateScreenPosition (Projectile.cs:299-323). The original's player-relative screen point
    /// is world minus the camera's top-left here.
    /// </summary>
    private void CalculateScreenPosition(int cameraLeft, int cameraTop)
    {
        _screenX = _worldX - cameraLeft;
        _screenY = _worldY - cameraTop;

        if (_screenX < -UpdateBuffer || _screenX > ViewWidth + UpdateBuffer
            || _screenY < -UpdateBuffer || _screenY > ViewHeight + UpdateBuffer)
        {
            _alive = false; // :310-313 too far away: destroyed
            _onScreen = false;
            _update = false;
        }
        else if (_screenX < -DrawBuffer || _screenX > ViewWidth + DrawBuffer
            || _screenY < -DrawBuffer || _screenY > ViewHeight + DrawBuffer)
        {
            _onScreen = false;
            _update = true;
        }
        else
        {
            _onScreen = true;
            _update = true;
        }
    }
}
