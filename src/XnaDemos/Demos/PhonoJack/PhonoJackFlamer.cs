namespace XnaDemos.Demos.PhonoJack;

/// <summary>A Flamer's state (FlamerPlatformer.cs:43-46). HURTING is never entered in the original and is not ported.</summary>
public enum PhonoJackFlamerState
{
    Stationary,
    Walking,
    Shooting,
}

/// <summary>The two Flamer strips (Flamer.xml:23-24). Stationary draws the shoot strip's frame 0 (FlamerPlatformer.cs:232-234).</summary>
public enum PhonoJackFlamerSheet
{
    Walk,
    Shoot,
}

/// <summary>
/// The Flamer enemy: FlamerPlatormer (FlamerPlatformer.cs; the class name is spelled that way in the
/// original) on top of BasePlatformerCharacter.cs (gravity and the wall / floor / head probes,
/// including the havehitwall / hitwallside flags the AI reads), as one headless class.
/// It walks, stops, turns and shoots fireballs (<see cref="PhonoJackProjectile"/>) at random.
///
/// Rolls: the original gave each Flamer its own freshly made Random (FlamerPlatformer.cs:61). This
/// port takes the demo's injected ctx.Random instead, one Next call per original rnd.Next and in
/// the same order, so the streams differ from the original's but each roll behaves the same.
///
/// The hurting state and strip (Flamer.xml:25, FlamerPlatformer.cs:344-385) are not ported:
/// nothing in the original ever sets it.
/// </summary>
public sealed class PhonoJackFlamer
{
    // ---- Flamer.xml ----
    /// <summary>Flamer.xml:9 (givendraworder): after the level (2), before the player (4).</summary>
    public const int DrawOrder = 3;
    /// <summary>px/ms walking speed. Flamer.xml:13.</summary>
    public const float TargetXSpeed = 0.15f;
    /// <summary>px/ms^2. Flamer.xml:13.</summary>
    public const float XAcceleration = 0.0003f;
    /// <summary>px/ms^2 slow-down before a shot. Flamer.xml:13.</summary>
    public const float XDeceleration = 0.0007f;
    /// <summary>1 in this many updates turns while walking. Flamer.xml:14.</summary>
    public const int ChangeDirectionTime = 100;
    /// <summary>1 in this many updates starts walking from standing. Flamer.xml:14.</summary>
    public const int MoveAfterShootingTimer = 50;
    /// <summary>1 in this many updates at full speed decides to shoot. Flamer.xml:14.</summary>
    public const int ShootingTimer = 50;
    /// <summary>Shooting updates before the fireball leaves. Flamer.xml:17.</summary>
    public const int FramesBeforeShooting = 40;
    /// <summary>Flamer.xml:20 (the only type, ProjectileLoader.cs:66).</summary>
    public const int ProjectileType = 0;
    /// <summary>Flamer.xml:23.</summary>
    public const int WalkingNumberFrames = 10, WalkingMsBetweenFrames = 200;
    /// <summary>Flamer.xml:23. Read-only fields rather than consts so both branches of the animation stay compiled.</summary>
    public static readonly bool WalkingReversible = false;
    /// <summary>Flamer.xml:24.</summary>
    public const int ShootingNumberFrames = 3, ShootingMsBetweenFrames = 400;
    /// <summary>Flamer.xml:24.</summary>
    public static readonly bool ShootingReversible = true;
    /// <summary>Frame size of both strips. Flamer.xml:23-24.</summary>
    public const int FrameWidth = 75, FrameHeight = 115;
    /// <summary>px outside the view before it stops drawing. Flamer.xml:26.</summary>
    public const int DrawBuffer = 150;
    /// <summary>px outside the view before it stops updating. Flamer.xml:26.</summary>
    public const int UpdateBuffer = 500;
    /// <summary>Collision box width. Flamer.xml:30.</summary>
    public const int CollisionWidth = 75;
    /// <summary>Collision box height (characterheight). Flamer.xml:30, FlamerPlatformer.cs:173.</summary>
    public const int CharacterHeight = 115;
    /// <summary>Flamer.xml:31 (lengthoffeetbasescale).</summary>
    public const float LengthOfFeetCheckScale = 0.2f;
    /// <summary>(int)(0.2f * 75) = 15 px under the feet (FlamerPlatformer.cs:175).</summary>
    public const int LengthOfFeetCheck = (int)(LengthOfFeetCheckScale * CollisionWidth);

    /// <summary>Origin (75 / 2, 115 / 2) = (37, 57) by int division (FlamerPlatformer.cs:184).</summary>
    public const int OriginX = FrameWidth / 2, OriginY = FrameHeight / 2;

    /// <summary>The engine view the culling uses (Parent.engine.ResolutionX/Y, BasePlatformerCharacter.cs:443-444).</summary>
    public const int ViewWidth = PhonoJackDemo.ScreenWidth, ViewHeight = PhonoJackDemo.ScreenHeight;

    /// <summary>"Content/CharacterSprites/Flamer/FlamerWalk_75x115" (FlamerPlatformer.cs:198, Flamer.xml:23).</summary>
    public const string WalkAsset = "PhonoJack/sprites/flamer/FlamerWalk_75x115";
    /// <summary>"Content/CharacterSprites/Flamer/Flamershoot_75x115" (FlamerPlatformer.cs:199, Flamer.xml:24).</summary>
    public const string ShootAsset = "PhonoJack/sprites/flamer/Flamershoot_75x115";

    private readonly Func<float, float, uint> _collision;
    private readonly int _worldWidth, _worldHeight;

    // BasePlatformerCharacter state.
    private float _frameTime;
    private float _worldX, _worldY, _xSpeed, _ySpeed;
    private float _screenX, _screenY;
    private bool _onScreen;          // BasePlatformerCharacter.cs:70
    private bool _update;            // BasePlatformerCharacter.cs:71 starts false
    private bool _grounded;          // :75
    private bool _haveHitWall;       // :79
    private int _hitWallSide;        // :80
    private bool _hitStickyWall;     // :85
    private const float GravityFactor = 1.0f; // :90, never changed for a Flamer

    // FlamerPlatormer state.
    private PhonoJackFlamerState _state = PhonoJackFlamerState.Stationary; // FlamerPlatformer.cs:189
    private bool _facingLeft;                                              // :188 starts RIGHT
    private bool _targetingShoot;                                          // :55
    private int _animationDirection = 1;                                   // :77
    private int _shootWaitFrameCount;                                      // :79
    private int _currentFrameWalking;                                      // :83
    private float _frameCountWalking;                                      // :84
    private int _currentFrameShooting;                                     // :93
    private float _frameCountShooting;                                     // :94
    private int _shotsFired;

    /// <param name="collisionPoint">ReturnCollisionPoint(x, y): 1 off the grid, else the packed mask value.</param>
    public PhonoJackFlamer(Func<float, float, uint> collisionPoint, int worldWidth, int worldHeight, float startX, float startY)
    {
        _collision = collisionPoint;
        _worldWidth = worldWidth;
        _worldHeight = worldHeight;
        _worldX = startX; // FlamerPlatformer.cs:181-182
        _worldY = startY;
    }

    /// <summary>Centre in world pixels.</summary>
    public float WorldX => _worldX;
    public float WorldY => _worldY;
    /// <summary>Last computed screen point (world minus camera).</summary>
    public float ScreenX => _screenX;
    public float ScreenY => _screenY;
    /// <summary>px/ms.</summary>
    public float XSpeed => _xSpeed;
    /// <summary>px/ms, down-positive.</summary>
    public float YSpeed => _ySpeed;
    public PhonoJackFlamerState State => _state;
    public bool FacingLeft => _facingLeft;
    public bool Grounded => _grounded;
    /// <summary>Drawn this frame (within 150 px of the view).</summary>
    public bool OnScreen => _onScreen;
    /// <summary>Updated (within 500 px of the view).</summary>
    public bool Updating => _update;
    /// <summary>Set by the last world move when it met a wall it can't climb (BasePlatformerCharacter.cs:257).</summary>
    public bool HaveHitWall => _haveHitWall;
    /// <summary>+1 right, -1 left: the side of the last wall hit (BasePlatformerCharacter.cs:258-259).</summary>
    public int HitWallSide => _hitWallSide;
    /// <summary>Fireballs this Flamer has let go.</summary>
    public int ShotsFired => _shotsFired;

    /// <summary>The strip to draw (FlamerPlatformer.cs:230-243).</summary>
    public PhonoJackFlamerSheet Sheet => _state == PhonoJackFlamerState.Walking ? PhonoJackFlamerSheet.Walk : PhonoJackFlamerSheet.Shoot;

    /// <summary>Source frame within <see cref="Sheet"/>; Stationary is the shoot strip's frame 0 (FlamerPlatformer.cs:232-234).</summary>
    public int Frame => _state switch
    {
        PhonoJackFlamerState.Walking => _currentFrameWalking,
        PhonoJackFlamerState.Shooting => _currentFrameShooting,
        _ => 0,
    };

    /// <summary>Asset path of a strip.</summary>
    public static string AssetFor(PhonoJackFlamerSheet sheet) => sheet == PhonoJackFlamerSheet.Walk ? WalkAsset : ShootAsset;

    // Test hooks.
    internal bool TargetingShoot => _targetingShoot;
    internal int ShootWaitFrameCount => _shootWaitFrameCount;

    /// <summary>
    /// One update: BasePlatformerCharacter.Update (BasePlatformerCharacter.cs:164-180) then the
    /// Flamer's AI (FlamerPlatformer.cs:207-214). The frame time is the float milliseconds, capped
    /// at 50 (:169-171). New fireballs go to <paramref name="toAdd"/>, as AddProjectile put them in
    /// screenPlatformer.listProjectilesToAdd (ProjectileLoader.cs:85).
    /// </summary>
    public void Update(float dt, int cameraLeft, int cameraTop, Random random, List<PhonoJackProjectile> toAdd)
    {
        if (_update)
        {
            _frameTime = Math.Min(dt * 1000f, PhonoJackPlayer.MaxFrameTime);
            UpdateAnimation();
            UpdateWorldPosition(toAdd);
        }
        CalculateScreenPosition(cameraLeft, cameraTop);
        if (_update) CalculateAI(random); // FlamerPlatformer.cs:210-213, with update as just recomputed
    }

    /// <summary>UpdateAnimation (FlamerPlatformer.cs:265-389), hurting left out.</summary>
    private void UpdateAnimation()
    {
        float frametime = _frameTime;
        switch (_state)
        {
            case PhonoJackFlamerState.Stationary: // :271-275 nothing
                break;

            case PhonoJackFlamerState.Walking: // :276-305
                _frameCountWalking += frametime;
                if (_frameCountWalking > WalkingMsBetweenFrames)
                {
                    _frameCountWalking = 0.0f;
                    _currentFrameWalking += _animationDirection;
                    if (WalkingReversible)
                    {
                        if (_animationDirection == 1)
                        {
                            if (_currentFrameWalking >= WalkingNumberFrames - 1) _animationDirection = -1;
                        }
                        else if (_currentFrameWalking <= 0) _animationDirection = 1;
                    }
                    else if (_currentFrameWalking >= WalkingNumberFrames)
                    {
                        _currentFrameWalking = 0;
                    }
                }
                break;

            case PhonoJackFlamerState.Shooting: // :306-343, once through the strip and back, then stand
                _frameCountShooting += frametime;
                if (_frameCountShooting > ShootingMsBetweenFrames)
                {
                    _frameCountShooting = 0.0f;
                    _currentFrameShooting += _animationDirection;
                    if (ShootingReversible)
                    {
                        if (_animationDirection == 1)
                        {
                            if (_currentFrameShooting >= ShootingNumberFrames - 1) _animationDirection = -1;
                        }
                        else if (_currentFrameShooting <= 0)
                        {
                            _state = PhonoJackFlamerState.Stationary;
                            _animationDirection = 1;
                        }
                    }
                    else if (_currentFrameShooting >= ShootingNumberFrames)
                    {
                        _state = PhonoJackFlamerState.Stationary;
                        _currentFrameShooting = 0;
                    }
                }
                break;
        }
    }

    /// <summary>CalculateAI (FlamerPlatformer.cs:393-473).</summary>
    private void CalculateAI(Random random)
    {
        // :398-411 a wall it can't pass: cancel any shot and face away from it
        if (_haveHitWall)
        {
            if (_targetingShoot) _targetingShoot = false;
            _facingLeft = _hitWallSide == 1;
        }

        switch (_state)
        {
            case PhonoJackFlamerState.Stationary: // :416-428
                if (_grounded)
                {
                    if (random.Next(MoveAfterShootingTimer) < 1)
                    {
                        _state = PhonoJackFlamerState.Walking;
                        _facingLeft = random.Next(2) != 0; // 0 is RIGHT
                    }
                }
                break;

            case PhonoJackFlamerState.Walking: // :429-465
                if (_grounded && !_targetingShoot)
                {
                    if (_facingLeft)
                    {
                        // :433-446 LEFT: at full speed roll to shoot, otherwise roll to turn
                        if (_xSpeed == -TargetXSpeed)
                        {
                            if (random.Next(ShootingTimer) < 1) _targetingShoot = true;
                        }
                        else if (random.Next(ChangeDirectionTime) < 1)
                        {
                            _xSpeed += 0.00001f; // :442 nudge so a badly grounded Flamer doesn't flip straight back
                            _facingLeft = false;
                        }
                    }
                    else
                    {
                        // :449-462 RIGHT: only rolls at full speed, shoot first, else turn
                        if (_xSpeed == TargetXSpeed)
                        {
                            if (random.Next(ShootingTimer) < 1) _targetingShoot = true;
                            else if (random.Next(ChangeDirectionTime) < 1)
                            {
                                _xSpeed -= 0.00001f; // :457
                                _facingLeft = true;
                            }
                        }
                    }
                }
                break;

            case PhonoJackFlamerState.Shooting: // :466-468 nothing
                break;
        }
    }

    /// <summary>UpdateWorldPosition (FlamerPlatformer.cs:477-561): the AI's speed, then the base move.</summary>
    private void UpdateWorldPosition(List<PhonoJackProjectile> toAdd)
    {
        float frametime = _frameTime;
        switch (_state)
        {
            case PhonoJackFlamerState.Stationary: // :483-485
                break;

            case PhonoJackFlamerState.Walking: // :486-526
                if (_grounded)
                {
                    if (_targetingShoot)
                    {
                        // :491-509 slow to a stop, then shoot for real
                        if (_facingLeft)
                        {
                            _xSpeed += XDeceleration * frametime;
                            if (_xSpeed >= 0.0f) { _xSpeed = 0.0f; _state = PhonoJackFlamerState.Shooting; }
                        }
                        else
                        {
                            _xSpeed -= XDeceleration * frametime;
                            if (_xSpeed <= 0.0f) { _xSpeed = 0.0f; _state = PhonoJackFlamerState.Shooting; }
                        }
                    }
                    else
                    {
                        // :512-523 speed up to the walking speed
                        if (_facingLeft)
                        {
                            if (_xSpeed > -TargetXSpeed) _xSpeed -= XAcceleration * frametime;
                            if (_xSpeed < -TargetXSpeed) _xSpeed = -TargetXSpeed;
                        }
                        else
                        {
                            if (_xSpeed < TargetXSpeed) _xSpeed += XAcceleration * frametime;
                            if (_xSpeed > TargetXSpeed) _xSpeed = TargetXSpeed;
                        }
                    }
                }
                break;

            case PhonoJackFlamerState.Shooting: // :527-553
                // The first Shooting update starts the count (targetingshoot is the marker).
                if (_targetingShoot)
                {
                    _shootWaitFrameCount = 1;
                    _targetingShoot = false;
                }
                if (_shootWaitFrameCount > 0)
                {
                    _shootWaitFrameCount++;
                    if (_shootWaitFrameCount > FramesBeforeShooting)
                    {
                        _shootWaitFrameCount = 0;
                        int d = _facingLeft ? -1 : 1; // :544-545
                        toAdd.Add(new PhonoJackProjectile(_collision, _worldX, _worldY, d)); // :546
                        _shotsFired++;
                    }
                }
                break;
        }

        BaseUpdateWorldPosition(); // :558
    }

    /// <summary>
    /// BasePlatformerCharacter.UpdateWorldPosition (BasePlatformerCharacter.cs:201-409), as
    /// PhonoJackPlayer ports it, plus the havehitwall / hitwallside flags (:249-259) the Flamer AI
    /// reads. Gravity factor 1, characterheight 115, feet check 15. Every probe point is
    /// bounds-checked as in the original (:229, :309, :364).
    /// </summary>
    private void BaseUpdateWorldPosition()
    {
        float frametime = _frameTime;
        bool contact = false;
        int heightOfHighestCollision = 0;

        // :207-246 sideways: probe a column at the leading foot edge, one update ahead.
        if (_xSpeed != 0.0f)
        {
            int wallCheckDirection = _xSpeed > 0.0f ? 1 : -1;
            float ty = _worldY + (CharacterHeight / 2) - PhonoJackPlayer.FloorCorrection;                     // :216
            float tx = _worldX + (1.0f * wallCheckDirection * (LengthOfFeetCheck / 2)) + (_xSpeed * frametime); // :218
            heightOfHighestCollision = 0;
            contact = false;
            _hitStickyWall = false;

            int rows = (int)(PhonoJackPlayer.LengthOfWallCheckScale * 1.0f * CharacterHeight); // :227
            for (int i = 0; i < rows; i++)
            {
                if (InWorld(tx, ty))
                {
                    uint c = _collision(tx, ty);
                    if (c != PhonoJackTileMask.NullValue && c != PhonoJackTileMask.ClearValue && c != PhonoJackPlayer.BlueValue)
                    {
                        if (c == PhonoJackTileMask.StickyValue) _hitStickyWall = true;
                        heightOfHighestCollision = i;
                        contact = true;
                    }
                }
                ty--; // :243 up the wall
            }
        }

        // :248-277 climb anything no steeper than 45 degrees, else note the wall and stop or bounce.
        _haveHitWall = false; // :249
        if (contact)
        {
            float slope = (1.0f * heightOfHighestCollision) / (1.0f * (LengthOfFeetCheck / 2.0f)); // :252
            if (slope <= 1.0f) _worldX += _xSpeed * frametime;
            else
            {
                _haveHitWall = true;                        // :257
                _hitWallSide = _xSpeed > 0.0f ? +1 : -1;    // :258-259
                if ((_xSpeed > PhonoJackPlayer.WallBounceTrigger || _xSpeed < -PhonoJackPlayer.WallBounceTrigger) && !_hitStickyWall)
                    _xSpeed = -1.0f * PhonoJackPlayer.WallBounceFactor * _xSpeed;
                else
                    _xSpeed = 0.0f;
                _worldX += _xSpeed * frametime;
            }
        }
        else
        {
            _worldX += _xSpeed * frametime;
        }

        // :282-286 gravity, then move.
        _ySpeed += (float)(frametime * PhonoJackPlayer.Gravity * GravityFactor);
        _worldY += _ySpeed * frametime;

        if (_ySpeed == 0.0f) return; // :291

        bool done = false;
        if (_ySpeed > 0.0f)
        {
            // :297-343 falling: raise the feet line until every pixel along it is clear.
            float ty = _worldY + (CharacterHeight / 2) - PhonoJackPlayer.FloorCorrection;
            bool firstPass = true;
            do
            {
                float tx = _worldX + -(LengthOfFeetCheck / 2); // :304
                contact = false;
                for (int i = 0; i < LengthOfFeetCheck; i++)
                {
                    if (InWorld(tx, ty))
                    {
                        uint c = _collision(tx, ty);
                        if (c != PhonoJackTileMask.NullValue && c != PhonoJackTileMask.ClearValue)
                        {
                            contact = true; // :315-319 (the sticky-wall and jump flags don't apply to a Flamer)
                            _grounded = true;
                        }
                    }
                    tx++;
                }
                if (contact)
                {
                    _ySpeed = 0.0f; // :329-330
                    ty--;
                }
                else
                {
                    done = true; // :335-338
                    _worldY = ty + PhonoJackPlayer.FloorCorrection - (CharacterHeight / 2);
                    if (firstPass) _grounded = false;
                }
                firstPass = false;
            } while (!done);
        }
        else
        {
            // :352-396 rising: push the head line down out of any ceiling, bouncing once.
            float ty = _worldY - ((CharacterHeight / 2) * PhonoJackPlayer.LengthOfWallCheckScale) + PhonoJackPlayer.FloorCorrection;
            bool firstContact = true;
            do
            {
                float tx = _worldX + -(LengthOfFeetCheck / 2); // :359
                contact = false;
                for (int i = 0; i < LengthOfFeetCheck; i++)
                {
                    if (InWorld(tx, ty))
                    {
                        uint c = _collision(tx, ty);
                        if (c != PhonoJackTileMask.NullValue && c != PhonoJackTileMask.ClearValue && c != PhonoJackPlayer.BlueValue)
                            contact = true;
                    }
                    tx++;
                }
                if (contact)
                {
                    if (firstContact) // :380-385
                    {
                        firstContact = false;
                        _ySpeed = _ySpeed * (1.0f * PhonoJackPlayer.HeadBounceFactor);
                    }
                    ty++;
                }
                else
                {
                    done = true; // :391-392
                    _worldY = ty - PhonoJackPlayer.FloorCorrection + ((CharacterHeight / 2) * PhonoJackPlayer.LengthOfWallCheckScale);
                }
            } while (!done);
        }

        // :400-406 bounce off the level edges
        if (_worldX < 0.0f) { _worldX = 0.0f; _xSpeed = -_xSpeed; }
        else if (_worldX > _worldWidth) { _worldX = _worldWidth; _xSpeed = -_xSpeed; }

        if (_worldY < 0.0f) { _worldY = 0.0f; _ySpeed = -_ySpeed; }
        else if (_worldY > _worldHeight) { _worldY = _worldHeight; _ySpeed = -_ySpeed; }
    }

    /// <summary>The original's probe guard (BasePlatformerCharacter.cs:229, :309, :364).</summary>
    private bool InWorld(float x, float y) => x > 0 && x < _worldWidth - 1 && y > 0 && y < _worldHeight - 1;

    /// <summary>
    /// CalculateScreenPosition for a non-player object (BasePlatformerCharacter.cs:435-457): the
    /// original's player-relative screen point is world minus the camera's top-left here.
    /// </summary>
    private void CalculateScreenPosition(int cameraLeft, int cameraTop)
    {
        _screenX = _worldX - cameraLeft;
        _screenY = _worldY - cameraTop;

        if (_screenX < -UpdateBuffer || _screenX > ViewWidth + UpdateBuffer
            || _screenY < -UpdateBuffer || _screenY > ViewHeight + UpdateBuffer)
        {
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
