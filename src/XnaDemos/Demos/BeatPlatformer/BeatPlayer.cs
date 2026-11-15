namespace XnaDemos.Demos.BeatPlatformer;

/// <summary>
/// PhonoJack's movement and per-pixel collision: a line-for-line port of
/// Player.ProcessInputAndMovement (legacy/BeatPlatformer/.../Player.cs:71-257).
///
/// Timestep: the original ran with a variable step. Its speeds are pixels per millisecond and its
/// accelerations (gravity, deceleration) pixels per ms^2, each multiplied by the real frame time in
/// ms (BEPE.cs:216-218). The port runs at a fixed 60 Hz and passes frameMs = dt * 1000 =
/// 1000 / 60 = 16.67 ms, so the same per-ms numbers give the same motion. The key accel (+/-0.1),
/// stick accel (0.04 * stick) and jump impulse (-2.5) were applied once per update in the original,
/// not scaled by frame time, so they stay once per 60 Hz step here.
///
/// The only change from the original is bounds safety: the floor walk-back, ceiling walk-forward
/// and step-up loops stop at the edge of the mask (the original could index above row 0, survey-B
/// hard bit 4). Running out of mask counts as "no move" for the y loops and as a wall for step-up.
/// Behaviour inside the mask is unchanged.
/// </summary>
public sealed class BeatPlayer
{
    /// <summary>px/ms^2. Player.cs:20.</summary>
    public const float Gravity = 0.008f;
    /// <summary>px/ms; the speed cap applied after moving. Player.cs:35.</summary>
    public const float MaxXSpeed = 1.0f;
    /// <summary>px/ms^2, applied whenever stick X is 0. Player.cs:37.</summary>
    public const float XDeceleration = 0.0025f;
    /// <summary>px/ms added per update while Right or Left is held. Player.cs:85, :92.</summary>
    public const float KeyAccel = 0.1f;
    /// <summary>px/ms per update per unit of left stick X. Player.cs:74.</summary>
    public const float StickAccel = 0.04f;
    /// <summary>px/ms subtracted from y speed once when jumping from the ground. Player.cs:106.</summary>
    public const float JumpImpulse = 2.5f;
    /// <summary>px/ms; the x probe looks at least this far ahead. Player.cs:186-190.</summary>
    public const float MinProbeSpeed = 2.0f;

    /// <summary>Starts STATIONARY with zero speed, facing RIGHT (BEPE.cs:209).</summary>
    public BeatPlayer(float x, float y)
    {
        X = x;
        Y = y;
    }

    public float X { get; set; }
    public float Y { get; set; }
    public float XSpeed { get; set; }
    public float YSpeed { get; set; }
    public bool Grounded { get; set; }
    /// <summary>Player.state == WALKING (Player.cs:254-256).</summary>
    public bool Walking { get; private set; }
    /// <summary>Player.direction == LEFT.</summary>
    public bool FacingLeft { get; set; }

    /// <summary>One update. Player.cs:71-257, in the original order.</summary>
    public void Step(float frameMs, bool right, bool left, bool jump, float stickX, LevelMask mask)
    {
        int levelWidth = mask.Width;
        int levelHeight = mask.Height;

        // 1. Stick and key acceleration, plus facing (Player.cs:74-94). Right wins over Left.
        XSpeed += stickX * StickAccel;
        if (stickX != 0.0f)
        {
            if (stickX > 0.0f) FacingLeft = false;
            else FacingLeft = true;
        }

        if (right)
        {
            FacingLeft = false;
            XSpeed += KeyAccel;
        }
        else
        {
            if (left)
            {
                FacingLeft = true;
                XSpeed -= KeyAccel;
            }
        }

        // 2. Jump from the ground; grounded is cleared either way (Player.cs:104-108).
        if (Grounded)
        {
            if (jump) YSpeed -= JumpImpulse;
            Grounded = false;
        }

        // 3. Deceleration whenever the stick is centred, keys or not (Player.cs:111-124).
        if (stickX == 0.0f)
        {
            if (XSpeed > 0)
            {
                XSpeed -= XDeceleration * frameMs;
                if (XSpeed < 0.0f) XSpeed = 0.0f;
            }
            else
            {
                XSpeed += XDeceleration * frameMs;
                if (XSpeed > 0.0f) XSpeed = 0.0f;
            }
        }

        // 4. Gravity (Player.cs:129).
        YSpeed = YSpeed + (Gravity * frameMs);

        // 5. Y probe (Player.cs:132-184).
        int probeY = (int)(Y + (YSpeed * frameMs));
        if (probeY < levelHeight - 1 && probeY > 0)
        {
            int column = (int)X;
            if (mask.IsEmpty(column, probeY))
            {
                // Nothing in the way.
                Y += YSpeed * frameMs;
            }
            else
            {
                // Start at the probe and work back to a clear pixel.
                int row = probeY;
                bool found = false;
                do
                {
                    if (YSpeed > 0)
                    {
                        if (row <= 0) break; // bounds guard: no clear pixel above, stay put
                        row--;
                        if (mask.IsEmpty(column, row))
                        {
                            Y = row;
                            found = true;
                            Grounded = true;
                        }
                    }
                    else
                    {
                        if (row >= levelHeight - 1) break; // bounds guard: no clear pixel below, stay put
                        row++;
                        if (mask.IsEmpty(column, row))
                        {
                            Y = row;
                            found = true;
                        }
                    }
                } while (!found);

                // Floor stops y speed; ceiling reverses it.
                if (YSpeed > 0) YSpeed = 0;
                else YSpeed = -YSpeed;
            }
        }
        else
        {
            YSpeed = 0.0f;
        }

        // 6. The probe looks at least MinProbeSpeed * frameMs ahead (Player.cs:186-190).
        float tempXSpeed = XSpeed;
        if (XSpeed > 0.0f)
        { if (XSpeed < MinProbeSpeed) tempXSpeed = MinProbeSpeed; }
        if (XSpeed < 0.0f)
        { if (XSpeed > -MinProbeSpeed) tempXSpeed = -MinProbeSpeed; }

        // 7. X probe: move, step up, or bounce off a wall (Player.cs:194-234).
        int probeX = (int)(X + (tempXSpeed * frameMs));
        if (probeX < levelWidth - 1 && probeX > 0)
        {
            if (mask.IsEmpty(probeX, (int)Y))
            {
                X += XSpeed * frameMs;
            }
            else
            {
                // Player.cs:211 truncates through decimal; kept so the limit rounds the same way.
                int limit = (int)Math.Abs((decimal)(tempXSpeed * frameMs));
                int rise = 0;
                bool done = false;
                do
                {
                    float fy = Y - rise;
                    // Bounds guard: above the top row there is nothing to step onto, so it is a wall.
                    // (fy in (-1, 0) truncates to row 0, as the original's cast did.)
                    if (fy <= -1f)
                    {
                        XSpeed = XSpeed * -1;
                        break;
                    }

                    if (mask.IsEmpty(probeX, (int)fy))
                    {
                        if (rise < limit)
                        {
                            // Low enough to step up onto.
                            X += XSpeed * frameMs;
                            Y = (float)(Y - rise);
                            done = true;
                        }
                        else
                        {
                            done = true;
                            XSpeed = XSpeed * -1;
                        }
                    }

                    rise++;
                } while (!done);
            }
        }
        else
        {
            XSpeed = 0.0f;
        }

        // 8. Keep inside the level (Player.cs:237-240).
        if (X < 0.0f) X = 0.0f;
        if (X > (float)(levelWidth - 1)) X = (float)(levelWidth - 1);
        if (Y < 0.0f) Y = 0.0f;
        if (Y > (float)(levelHeight - 1)) Y = (float)(levelHeight - 1);

        // 9. Speed cap, after the move (Player.cs:244-251).
        if (XSpeed >= 0)
        {
            if (XSpeed > MaxXSpeed) XSpeed = MaxXSpeed;
        }
        else
        {
            if (XSpeed < -MaxXSpeed) XSpeed = -MaxXSpeed;
        }

        // 10. State (Player.cs:254-256).
        Walking = XSpeed != 0.0f;
    }
}
