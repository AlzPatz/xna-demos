namespace XnaDemos.Demos.PhonoJack;

/// <summary>The player's movement state (PhonoJackPlatformer.cs:65-68).</summary>
public enum PhonoJackPlayerState
{
    Stationary,
    Walking,
    Running,
    Jumping,
}

/// <summary>
/// The six sprite strips PhonoJackPlatformer loads (PhonoJack.xml:32-37, PhonoJackPlatformer.cs:274-279).
/// Falling has no strip of its own: it is the end of the Jump strip (PhonoJackPlatformer.cs:412-416).
/// </summary>
public enum PhonoJackSheet
{
    Stand,
    Walk,
    Run,
    Skid,
    Jump,
    Slide,
}

/// <summary>
/// PhonoJack himself: BasePlatformerCharacter.cs (gravity, the wall / floor / head probes against
/// the collision map) and PhonoJackPlatformer.cs (run, skid, variable jump, wall slide, wall jump,
/// animation) as one headless class. Speeds are px per ms, applied per update with the update's
/// float milliseconds, in the original's order: animation, world position, then input
/// (BasePlatformerCharacter.cs:164-180, PhonoJackPlatformer.cs:286-293).
/// Collision goes through a ReturnCollisionPoint-style lookup (the demo passes
/// <see cref="PhonoJackTileMask.Raw"/>): 1 outside the grid, the packed mask pixel otherwise.
/// </summary>
public sealed class PhonoJackPlayer
{
    // ---- Movement (PhonoJack.xml) ----
    /// <summary>px/ms^2 with fast acceleration held. PhonoJack.xml:13.</summary>
    public const float XAccelerationHigh = 0.0010f;
    /// <summary>px/ms^2, normal ground acceleration. PhonoJack.xml:13.</summary>
    public const float XAccelerationLow = 0.00022f;
    /// <summary>
    /// px/ms^2 in the air. PhonoJack.xml:13 has 0.0005; this is x3 of the original (operator tuning, 2026-11-28),
    /// a deliberate departure for more air control.
    /// </summary>
    public const float XAccelerationAir = 0.0015f;
    /// <summary>px/ms^2 slow-down on the ground with no input. PhonoJack.xml:13 (xdecelerationair 0.0005 there is never read).</summary>
    public const float XDeceleration = 0.0018f;
    /// <summary>px/ms. PhonoJack.xml:13.</summary>
    public const float MaxXSpeed = 1.0f;
    /// <summary>px/ms above which walking becomes running. PhonoJack.xml:14 (runbreakoutspeed).</summary>
    public const float RunSpeed = 0.6f;
    /// <summary>
    /// px/ms jump impulse. PhonoJack.xml:15 (instantyspeed) has 1.2; this is x1.5 of the original
    /// (operator tuning, 2026-11-28), a deliberate departure for a higher jump. The wall jump uses it too.
    /// </summary>
    public const float JumpInstantSpeed = 1.8f;
    /// <summary>px/ms^2 boost while jump is held. PhonoJack.xml:15 (yacceleration).</summary>
    public const float JumpAcceleration = 0.002f;
    /// <summary>px/ms sideways impulse off a sticky wall. PhonoJack.xml:15 (walljumpinstantxspeed).</summary>
    public const float WallJumpXInstantSpeed = 0.4f;
    /// <summary>ms the boost can last. PhonoJack.xml:15 (maxjumpaccelerationtime).</summary>
    public const int MaxJumpAccTime = 250;

    // ---- World interaction (PhonoJack.xml) ----
    /// <summary>px probed past the feet edge for a sticky wall. PhonoJack.xml:20.</summary>
    public const int MaxDistanceToRedWall = 4;
    /// <summary>Airborne updates before a fall counts as a jump. PhonoJack.xml:23.</summary>
    public const int FramesToConfirmJump = 10;
    /// <summary>Airborne updates before the Jumping animation starts. PhonoJack.xml:23.</summary>
    public const int FramesToConfirmJumpAnimation = 20;
    /// <summary>Collision box width. PhonoJack.xml:27.</summary>
    public const int CollisionWidth = 105;
    /// <summary>Collision box height (characterheight). PhonoJack.xml:27, PhonoJackPlatformer.cs:244.</summary>
    public const int CharacterHeight = 135;
    /// <summary>PhonoJack.xml:28 (lengthoffeetbasescale).</summary>
    public const float LengthOfFeetCheckScale = 0.4f;
    /// <summary>(int)(0.4f * 105) = 42 px under the feet (PhonoJackPlatformer.cs:246).</summary>
    public const int LengthOfFeetCheck = (int)(LengthOfFeetCheckScale * CollisionWidth);

    // ---- Base character (BasePlatformerCharacter.cs) ----
    /// <summary>px/ms^2. BasePlatformerCharacter.cs:49.</summary>
    public const float Gravity = 0.0035f;
    /// <summary>|xspeed| above which a non-sticky wall bounces. BasePlatformerCharacter.cs:91.</summary>
    public const float WallBounceTrigger = 0.5f;
    /// <summary>BasePlatformerCharacter.cs:93.</summary>
    public const float HeadBounceFactor = 0.4f;
    /// <summary>BasePlatformerCharacter.cs:94.</summary>
    public const float WallBounceFactor = 0.4f;
    /// <summary>Height of the wall probe as a share of the character. BasePlatformerCharacter.cs:99.</summary>
    public const float LengthOfWallCheckScale = 0.7f;
    /// <summary>Pixels up from the bottom the feet probe starts. BasePlatformerCharacter.cs:102.</summary>
    public const int FloorCorrection = 6;
    /// <summary>Largest update in ms. BasePlatformerCharacter.cs:171.</summary>
    public const float MaxFrameTime = 50.0f;
    /// <summary>Gravity share while beside a sticky wall. PhonoJackPlatformer.cs:890, :913.</summary>
    public const float StickyWallGravityFactor = 0.5f;
    /// <summary>"BLUE" (BasePlatformerCharacter.cs:33): ignored by the wall and head probes.</summary>
    public const uint BlueValue = 2;

    // ---- Animation (PhonoJack.xml:32-37) ----
    /// <summary>Frame size of every strip. PhonoJack.xml:32-37.</summary>
    public const int FrameWidth = 105, FrameHeight = 135;
    /// <summary>PhonoJack.xml:32.</summary>
    public const int StandingNumberFrames = 3, StandingMsBetweenFrames = 400;
    /// <summary>PhonoJack.xml:33.</summary>
    public const int WalkingNumberFrames = 10, WalkingMsBetweenFrames = 50;
    /// <summary>PhonoJack.xml:34.</summary>
    public const int RunningNumberFrames = 10, RunningMsBetweenFrames = 50;
    /// <summary>PhonoJack.xml:35.</summary>
    public const int JumpingNumberFrames = 3, JumpingNumberArcFrames = 3, JumpingArcMsBetweenFrames = 80;
    /// <summary>
    /// The rising frames' ms. PhonoJackPlatformer.cs:226 reads "msbetweenframes" from the Running
    /// node (50, PhonoJack.xml:34), not Jumping's 80 (PhonoJack.xml:35); ported as the original ran.
    /// </summary>
    public const int JumpingMsBetweenFrames = RunningMsBetweenFrames;
    /// <summary>PhonoJack.xml:36.</summary>
    public const int WallSlidingNumberFrames = 3, WallSlidingMsBetweenFrames = 50;
    /// <summary>PhonoJack.xml:37.</summary>
    public const int SkiddingNumberFrames = 3, SkiddingMsBetweenFrames = 50;

    /// <summary>Wall sides (PhonoJackPlatformer.cs:34-35).</summary>
    public const int Left = -1, Right = 1;

    private readonly Func<float, float, uint> _collision;
    private readonly int _worldWidth, _worldHeight;

    // BasePlatformerCharacter state.
    private float _frameTime;
    private float _worldX, _worldY, _xSpeed, _ySpeed;
    private bool _grounded, _haveJumped, _stillJumping;
    private bool _hitStickyWall, _nextToStickyWall;
    private float _gravityFactor = 1.0f;                // BasePlatformerCharacter.cs:90

    // PhonoJackPlatformer state.
    private int _wallSide = Left;                       // :38
    private bool _highAcc;                              // :43
    private PhonoJackPlayerState _state = PhonoJackPlayerState.Stationary; // :255
    private bool _facingLeft;                           // :256 starts facing right
    private bool _justNextToRedWall, _confirmJump, _confirmJumpAnimation; // :76-78
    private bool _skidding;                             // :115
    private int _jumpAccTimer, _confirmCount, _confirmAnimationCount; // :122, :124-125
    private bool _reachedPeak, _finishedArc;            // :126-127
    private int _standingFrame, _walkingFrame, _runningFrame, _wallSlidingFrame, _skiddingFrame;
    private float _standingCount, _walkingCount, _runningCount, _wallSlidingCount, _skiddingCount;
    private int _currentJumpFrame, _jumpAnimationDirection = 1, _currentArcFrame; // :132-135
    private float _jumpTimeCount, _arcTimeCount;
    private int _wallSlideAnimationDirection = 1;       // :147

    /// <param name="collisionPoint">ReturnCollisionPoint(x, y): 1 off the grid, else the packed mask value.</param>
    public PhonoJackPlayer(Func<float, float, uint> collisionPoint, int worldWidth, int worldHeight, float startX, float startY)
    {
        _collision = collisionPoint;
        _worldWidth = worldWidth;
        _worldHeight = worldHeight;
        _worldX = startX; // BasePlatformerCharacter.cs:138-139
        _worldY = startY;
    }

    /// <summary>Centre of the character in world pixels.</summary>
    public float WorldX => _worldX;
    public float WorldY => _worldY;
    /// <summary>px/ms.</summary>
    public float XSpeed => _xSpeed;
    /// <summary>px/ms, down-positive.</summary>
    public float YSpeed => _ySpeed;
    public bool Grounded => _grounded;
    public bool IsNextToStickyWall => _nextToStickyWall;
    /// <summary><see cref="Left"/> or <see cref="Right"/>: the side of the last sticky wall found.</summary>
    public int WallSide => _wallSide;
    public PhonoJackPlayerState State => _state;
    public bool FacingLeft => _facingLeft;

    // Test hooks.
    internal bool ReachedPeak => _reachedPeak;
    internal bool FinishedArc => _finishedArc;
    internal int JumpFrame => _currentJumpFrame;
    internal int ArcFrame => _currentArcFrame;
    internal bool Skidding => _skidding;
    internal void SetPosition(float x, float y) { _worldX = x; _worldY = y; }

    /// <summary>The strip Draw uses for the current state (PhonoJackPlatformer.cs:306-423).</summary>
    /// <remarks>
    /// Ground flicker: on a flat floor the 16.67 ms gravity step leaves Grounded false for one update
    /// about every 34. No extra debounce or deeper probe was added, because the sheet already ignores
    /// it: it follows <see cref="State"/>, and an airborne player only becomes Jumping after
    /// FramesToConfirmJumpAnimation (20) airborne updates in a row (UpdateAnimation, :481-491), or on
    /// a jump press. One airborne update leaves the Walk/Run/Stand sheet as it was. That is the
    /// smallest fix (none) and keeps the physics unchanged. PhonoJackPlayerTests
    /// RunningOnAFlatFloorFor600UpdatesNeverDrawsTheJumpSheet covers it.
    /// </remarks>
    public PhonoJackSheet Sheet => _state switch
    {
        PhonoJackPlayerState.Walking => _skidding ? PhonoJackSheet.Skid : PhonoJackSheet.Walk,   // :319-341
        PhonoJackPlayerState.Running => _skidding ? PhonoJackSheet.Skid : PhonoJackSheet.Run,    // :342-364
        PhonoJackPlayerState.Jumping => _nextToStickyWall ? PhonoJackSheet.Slide : PhonoJackSheet.Jump, // :365-422
        _ => PhonoJackSheet.Stand,                                                              // :308-318
    };

    /// <summary>Source frame index within <see cref="Sheet"/> (PhonoJackPlatformer.cs:314-416).</summary>
    public int Frame => Sheet switch
    {
        PhonoJackSheet.Stand => _standingFrame,
        PhonoJackSheet.Walk => _walkingFrame,
        PhonoJackSheet.Run => _runningFrame,
        PhonoJackSheet.Skid => _skiddingFrame,
        PhonoJackSheet.Slide => _wallSlidingFrame,
        _ => !_reachedPeak ? _currentJumpFrame                                       // :394-399 rising
            : !_finishedArc ? _currentArcFrame + 1                                    // :403-408 arc
            : ((2 * JumpingNumberFrames) + JumpingNumberArcFrames - 1) - _currentJumpFrame, // :412-416 falling
    };

    /// <summary>
    /// Horizontal flip (PhonoJackPlatformer.cs:310-391): facing left, except Skid flips the other way
    /// (:333-334, :355-356) and Slide flips when the wall is on the right (:372-374).
    /// </summary>
    public bool Flip => Sheet switch
    {
        PhonoJackSheet.Skid => !_facingLeft,
        PhonoJackSheet.Slide => _wallSide == Right,
        _ => _facingLeft,
    };

    /// <summary>Asset path of a strip (PhonoJack.xml:32-37 filenames; MANIFEST sprites table).</summary>
    public static string AssetFor(PhonoJackSheet sheet) => "PhonoJack/sprites/phonojack/" + (sheet switch
    {
        PhonoJackSheet.Stand => "PhonoStand_105x135",
        PhonoJackSheet.Walk => "PhonoWalk_105x135",
        PhonoJackSheet.Run => "PhonoRun_105x135",
        PhonoJackSheet.Skid => "PhonoSkid_105x135",
        PhonoJackSheet.Jump => "PhonoJump_105x135",
        _ => "PhonoSlide_105x135",
    });

    /// <summary>
    /// One update (BasePlatformerCharacter.cs:164-180 then PhonoJackPlatformer.cs:286-293). The
    /// frame time is the float milliseconds (ElapsedGameTime.TotalMilliseconds, :169), 16.67 at 60 Hz,
    /// capped at 50 (:171).
    /// </summary>
    public void Update(float dt, PhonoJackPlayerInput input)
    {
        _frameTime = Math.Min(dt * 1000f, MaxFrameTime);
        UpdateAnimation();
        UpdateWorldPosition();
        ProcessInput(input);
    }

    /// <summary>PhonoJackPlatformer.cs:438-641.</summary>
    private void UpdateAnimation()
    {
        float frametime = _frameTime;
        if (_grounded)
        {
            // :443-447 reset confirm jump
            _confirmJump = false;
            _confirmJumpAnimation = false;
            _confirmCount = 0;
            _confirmAnimationCount = 0;

            if (_xSpeed != 0.0f) // :449-454
            {
                if (_xSpeed > RunSpeed || _xSpeed < -RunSpeed) _state = PhonoJackPlayerState.Running;
                else _state = PhonoJackPlayerState.Walking;
            }
            else _state = PhonoJackPlayerState.Stationary;

            if (_state == PhonoJackPlayerState.Running || _state == PhonoJackPlayerState.Walking) // :456-462
            {
                _skidding = false;
                if (_xSpeed > 0.0f && _facingLeft) _skidding = true;
                if (_xSpeed < 0.0f && !_facingLeft) _skidding = true;
            }
            else _skidding = false;
        }
        else
        {
            // :470-479 wait some airborne updates before calling it a jump
            if (_confirmJump) _confirmCount = 0;
            else
            {
                _confirmCount++;
                if (_confirmCount >= FramesToConfirmJump) _confirmJump = true;
            }
            // :481-491
            if (_confirmJumpAnimation)
            {
                _state = PhonoJackPlayerState.Jumping;
                _confirmAnimationCount = 0;
            }
            else
            {
                _confirmAnimationCount++;
                if (_confirmAnimationCount >= FramesToConfirmJumpAnimation) _confirmJumpAnimation = true;
            }
        }

        switch (_state)
        {
            case PhonoJackPlayerState.Stationary: // :498-508
                _standingCount += frametime;
                if (_standingCount > StandingMsBetweenFrames)
                {
                    _standingCount = 0;
                    _standingFrame += 1;
                    if (_standingFrame >= StandingNumberFrames) _standingFrame = 0;
                }
                break;

            case PhonoJackPlayerState.Running: // :510-533
                if (!_skidding)
                {
                    _runningCount += frametime;
                    if (_runningCount > RunningMsBetweenFrames)
                    {
                        _runningCount = 0;
                        _runningFrame += 1;
                        if (_runningFrame >= RunningNumberFrames) _runningFrame = 0;
                    }
                }
                else
                {
                    _skiddingCount += frametime;
                    if (_skiddingCount > SkiddingMsBetweenFrames)
                    {
                        _skiddingCount = 0;
                        _skiddingFrame += 1;
                        if (_skiddingFrame >= SkiddingNumberFrames) _skiddingFrame = 0;
                    }
                }
                break;

            case PhonoJackPlayerState.Walking: // :535-548, speed-scaled; the skid frame is not advanced here
            {
                float factor = _xSpeed > 0.0f ? _xSpeed / RunSpeed : -_xSpeed / RunSpeed;
                _walkingCount += frametime * factor;
                if (_walkingCount > WalkingMsBetweenFrames)
                {
                    _walkingCount = 0;
                    _walkingFrame += 1;
                    if (_walkingFrame >= WalkingNumberFrames) _walkingFrame = 0;
                }
                break;
            }

            case PhonoJackPlayerState.Jumping: // :550-638
                if (_nextToStickyWall)
                {
                    _wallSlidingCount += frametime;
                    if (_wallSlidingCount > WallSlidingMsBetweenFrames)
                    {
                        _wallSlidingCount = 0.0f;
                        if (_wallSlideAnimationDirection == 1)
                        {
                            _wallSlidingFrame++;
                            if (_wallSlidingFrame >= WallSlidingNumberFrames)
                            {
                                _wallSlidingFrame -= 2;
                                _wallSlideAnimationDirection = -1;
                            }
                        }
                        else
                        {
                            _wallSlidingFrame--;
                            if (_wallSlidingFrame < 0)
                            {
                                _wallSlidingFrame += 2;
                                _wallSlideAnimationDirection = +1;
                            }
                        }
                    }
                }
                else
                {
                    if (_reachedPeak && !_finishedArc)
                    {
                        _arcTimeCount += frametime;
                        if (_arcTimeCount > JumpingArcMsBetweenFrames)
                        {
                            _arcTimeCount = 0;
                            _currentArcFrame++;
                            if (_currentArcFrame >= JumpingNumberArcFrames)
                            {
                                _finishedArc = true;
                                _currentArcFrame = 0;
                                _arcTimeCount = 0;
                            }
                        }
                    }
                    else
                    {
                        // Normal jumping: ping-pong the rising frames.
                        _jumpTimeCount += frametime;
                        if (_jumpTimeCount > JumpingMsBetweenFrames)
                        {
                            _jumpTimeCount = 0;
                            if (_jumpAnimationDirection == 1)
                            {
                                _currentJumpFrame++;
                                if (_currentJumpFrame >= JumpingNumberFrames)
                                {
                                    _currentJumpFrame -= 2;
                                    _jumpAnimationDirection = -1;
                                }
                            }
                            else
                            {
                                _currentJumpFrame--;
                                if (_currentJumpFrame < 0)
                                {
                                    _currentJumpFrame += 2;
                                    _jumpAnimationDirection = 1;
                                }
                            }
                        }
                    }

                    // :628-636 the peak is when yspeed turns positive
                    if (!_reachedPeak && !_finishedArc)
                    {
                        if (_ySpeed > 0.0f)
                        {
                            _currentArcFrame = 0;
                            _arcTimeCount = 0;
                            _reachedPeak = true;
                        }
                    }
                }
                break;
        }
    }

    /// <summary>PhonoJackPlatformer.cs:880-943: the base move, then the sticky-wall pass.</summary>
    private void UpdateWorldPosition()
    {
        BaseUpdateWorldPosition();

        // Sticky ("red", in fact green) walls.
        if (IsNextToGreenWall(Right))
        {
            _gravityFactor = StickyWallGravityFactor; // :890
            _wallSide = Right;
            _nextToStickyWall = true;
            if (!_justNextToRedWall)
            {
                // :897-900 one time, stop the fall, and close the gap if moving into the wall
                _ySpeed = 0.0f;
                _justNextToRedWall = true;
                if (_xSpeed > 0.0f) _worldX += (float)DistanceToGreenWall(Right) - 1;
            }
            else
            {
                // :902-905 this else makes the stop above happen every other update
                _justNextToRedWall = false;
            }
        }
        else if (IsNextToGreenWall(Left))
        {
            _gravityFactor = StickyWallGravityFactor; // :913
            _wallSide = Left;
            _nextToStickyWall = true;
            if (!_justNextToRedWall)
            {
                _ySpeed = 0.0f; // :921-924
                _justNextToRedWall = true;
                if (_xSpeed < 0.0f) _worldX -= ((float)DistanceToGreenWall(Left) - 1);
            }
            else
            {
                _justNextToRedWall = false; // :926-929
            }
        }
        else
        {
            // :932-940 not next to any sticky wall
            _justNextToRedWall = false;
            _nextToStickyWall = false;
            _gravityFactor = 1.0f;
        }
    }

    /// <summary>
    /// BasePlatformerCharacter.cs:201-409. Every probe point is bounds-checked as in the original
    /// (:229, :309, :364), so the walk-back loops end once the probe row leaves the world: contact
    /// can only be found inside it.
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
            float ty = _worldY + (CharacterHeight / 2) - FloorCorrection;                                   // :216
            float tx = _worldX + (1.0f * wallCheckDirection * (LengthOfFeetCheck / 2)) + (_xSpeed * frametime); // :218
            heightOfHighestCollision = 0;
            contact = false;
            _hitStickyWall = false;

            int rows = (int)(LengthOfWallCheckScale * 1.0f * CharacterHeight); // :227
            for (int i = 0; i < rows; i++)
            {
                if (InWorld(tx, ty))
                {
                    uint c = _collision(tx, ty);
                    if (c != PhonoJackTileMask.NullValue && c != PhonoJackTileMask.ClearValue && c != BlueValue)
                    {
                        if (c == PhonoJackTileMask.StickyValue) _hitStickyWall = true;
                        heightOfHighestCollision = i;
                        contact = true;
                    }
                }
                ty--; // :243 up the wall
            }
        }

        // :248-277 climb anything no steeper than 45 degrees, else stop or bounce.
        if (contact)
        {
            float slope = (1.0f * heightOfHighestCollision) / (1.0f * (LengthOfFeetCheck / 2.0f)); // :252
            if (slope <= 1.0f) _worldX += _xSpeed * frametime;
            else
            {
                if ((_xSpeed > WallBounceTrigger || _xSpeed < -WallBounceTrigger) && !_hitStickyWall)
                    _xSpeed = -1.0f * WallBounceFactor * _xSpeed;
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
        _ySpeed += (float)(frametime * Gravity * _gravityFactor);
        _worldY += _ySpeed * frametime;

        if (_ySpeed == 0.0f) return; // :291

        bool done = false;
        if (_ySpeed > 0.0f)
        {
            // :297-343 falling: raise the feet line until every pixel along it is clear.
            float ty = _worldY + (CharacterHeight / 2) - FloorCorrection;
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
                            contact = true;
                            _nextToStickyWall = false; // :316-319
                            _grounded = true;
                            _haveJumped = false;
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
                    _worldY = ty + FloorCorrection - (CharacterHeight / 2);
                    if (firstPass) _grounded = false;
                }
                firstPass = false;
            } while (!done);
        }
        else
        {
            // :352-396 rising: push the head line down out of any ceiling, bouncing once.
            float ty = _worldY - ((CharacterHeight / 2) * LengthOfWallCheckScale) + FloorCorrection;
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
                        if (c != PhonoJackTileMask.NullValue && c != PhonoJackTileMask.ClearValue && c != BlueValue)
                            contact = true;
                    }
                    tx++;
                }
                if (contact)
                {
                    if (firstContact) // :380-385
                    {
                        _stillJumping = false;
                        firstContact = false;
                        _ySpeed = _ySpeed * (1.0f * HeadBounceFactor);
                    }
                    ty++;
                }
                else
                {
                    done = true; // :391-392
                    _worldY = ty - FloorCorrection + ((CharacterHeight / 2) * LengthOfWallCheckScale);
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

    /// <summary>ReturnIfNextToGreenWall (PhonoJackPlatformer.cs:836-854): a sticky pixel within 4 px of the foot edge at mid body.</summary>
    private bool IsNextToGreenWall(int direction) => FindGreenWall(direction) >= 0;

    /// <summary>The int overload (PhonoJackPlatformer.cs:858-876): the probe index of the sticky pixel, or 0.</summary>
    private int DistanceToGreenWall(int direction) => Math.Max(0, FindGreenWall(direction));

    private int FindGreenWall(int direction)
    {
        float tx = _worldX + (1.0f * direction * (LengthOfFeetCheck / 2)); // :840
        float ty = _worldY;                                                 // :841 middle of body
        for (int i = 0; i < MaxDistanceToRedWall; i++)
        {
            if (InWorld(tx, ty) && _collision(tx, ty) == PhonoJackTileMask.StickyValue) return i;
            tx += 1.0f * direction; // :849 (directiontocheck is the same value as direction at both calls)
        }
        return -1;
    }

    /// <summary>PhonoJackPlatformer.cs:645-832.</summary>
    private void ProcessInput(PhonoJackPlayerInput input)
    {
        float frametime = _frameTime;
        float stick = input.StickX;

        if (stick != 0.0f || input.Left || input.Right) // :649
        {
            if (_grounded)
            {
                float acc = _highAcc ? XAccelerationHigh : XAccelerationLow; // :655 fast or slow

                // :658-663 / :683-689 stick: acceleration against the motion also gets the deceleration push
                if ((stick > 0 && _xSpeed > 0) || (stick < 0 && _xSpeed < 0))
                    _xSpeed += (float)(stick * frametime * acc);
                else
                    _xSpeed += (float)(stick * frametime * (acc + XDeceleration));

                // :667-677 / :693-703 keyboard
                if ((input.Right && _xSpeed > 0) || (input.Left && _xSpeed < 0))
                {
                    if (input.Right) _xSpeed += frametime * acc;
                    if (input.Left) _xSpeed -= frametime * acc;
                }
                else
                {
                    if (input.Right) _xSpeed += frametime * (acc + XDeceleration);
                    if (input.Left) _xSpeed -= frametime * (acc + XDeceleration);
                }
            }
            else
            {
                // :710-712 in the air
                _xSpeed += (float)(stick * frametime * XAccelerationAir);
                if (input.Right) _xSpeed += frametime * XAccelerationAir;
                if (input.Left) _xSpeed -= frametime * XAccelerationAir;
            }

            // :716-720 facing
            _facingLeft = !(stick > 0.0f);
            if (input.Left) _facingLeft = true;
            if (input.Right) _facingLeft = false;
        }
        else if (_grounded)
        {
            // :724-737 no input on the ground: slow down
            if (_xSpeed > 0)
            {
                _xSpeed -= XDeceleration * frametime;
                if (_xSpeed < 0.0f) _xSpeed = 0.0f;
            }
            else
            {
                _xSpeed += XDeceleration * frametime;
                if (_xSpeed > 0.0f) _xSpeed = 0.0f;
            }
        }

        // :742-749 top speed
        if (_xSpeed > 0 && _xSpeed > MaxXSpeed) _xSpeed = MaxXSpeed;
        if (_xSpeed < 0 && _xSpeed < -MaxXSpeed) _xSpeed = -MaxXSpeed;

        if (_grounded | !_confirmJump) // :753 also lets a just-walked-off-a-step player jump
        {
            // :756-776. The original took pad B pressed or key X held; held is used for both.
            if (!_haveJumped && input.JumpDown)
            {
                _haveJumped = true;
                _grounded = false;
                _ySpeed -= JumpInstantSpeed;
                _stillJumping = true;
                _jumpAccTimer = 0;
                _reachedPeak = false;
                _finishedArc = false;
                _currentArcFrame = 0;
                _arcTimeCount = 0;
                _state = PhonoJackPlayerState.Jumping;
            }
        }
        else
        {
            // :782-804 wall jump: pressed beside a sticky wall
            if (input.JumpPressed && _nextToStickyWall)
            {
                _ySpeed = 0.0f;
                _reachedPeak = false;
                _finishedArc = false;
                _currentArcFrame = 0;
                _arcTimeCount = 0;
                _state = PhonoJackPlayerState.Jumping;
                _xSpeed = -_wallSide * WallJumpXInstantSpeed;
                _facingLeft = _wallSide > 0;
                _grounded = false;
                _ySpeed = -JumpInstantSpeed;
                _stillJumping = true;
                _jumpAccTimer = 0;
            }

            // :807-821 held: boost for up to 250 ms, never on a sticky wall
            if (input.JumpDown && _stillJumping && !_nextToStickyWall)
            {
                _jumpAccTimer += (int)frametime;
                if (_jumpAccTimer < MaxJumpAccTime) _ySpeed -= JumpAcceleration * frametime;
                else _stillJumping = false;
            }
            if (input.JumpReleased) _stillJumping = false; // :822-825
        }

        // :829-831 fast acceleration
        if (input.FastPressed) _highAcc = true;
        if (input.FastDown) _highAcc = true;
        if (input.FastReleased) _highAcc = false;
    }
}
