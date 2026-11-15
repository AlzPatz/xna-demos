using System.Numerics;
using XnaDemos.Demos.CarHandling.Model;
using XnaDemos.Framework;

namespace XnaDemos.Demos.CarHandling;

/// <summary>
/// The ground surface per track pixel: a port of obj_TrackMask.cs:16-59
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Track/obj_TrackMask.cs) plus
/// CalculateSurfaceUnderTyres, Car.cs:211-251 (.../Car/Car.cs).
/// 1 = tarmac (0,0,0), 2 = grass (50,100,0), 3 = sand/gravel (255,255,0), 0 = anything else.
/// XNA's Color equality compares alpha too, and new Color(r,g,b) has alpha 255
/// (obj_TrackMask.cs:37, 42, 47), so only opaque pixels match.
/// </summary>
public sealed class TrackMask
{
    /// <summary>obj_TrackMask.cs:40.</summary>
    public const short Tarmac = 1;
    /// <summary>obj_TrackMask.cs:45.</summary>
    public const short Grass = 2;
    /// <summary>obj_TrackMask.cs:50.</summary>
    public const short Sand = 3;

    /// <summary>
    /// Wheel centres on the 240x90 car sprite, px, in model order FL FR RL RR (Game1.cs:137-140:
    /// fl (186.5, 9.5), fr (186.5, 80.5), rl (33.5, 9.5), rr (33.5, 80.5)).
    /// </summary>
    private static readonly Vector2[] WheelSpritePixels =
    {
        new(186.5f, 9.5f),  // FL, Game1.cs:139
        new(186.5f, 80.5f), // FR, Game1.cs:140
        new(33.5f, 9.5f),   // RL, Game1.cs:137
        new(33.5f, 80.5f),  // RR, Game1.cs:138
    };

    /// <summary>
    /// Wheel centres relative to the sprite centre, sprite px (v2_offset_wheel_*_texture_pixels,
    /// Game1.cs:137-140), FL FR RL RR.
    /// </summary>
    public static readonly Vector2[] WheelOffsetsSpritePixels = WheelSpritePixels
        .Select(p => p - new Vector2(0.5f * CarModel.CarSpriteWidthPx, 0.5f * CarModel.CarSpriteHeightPx))
        .ToArray();

    /// <summary>
    /// Wheel centres relative to the car centre, track px: the sprite offsets times the 0.22
    /// sprite scale (v2_offset_wheel_*_level_pixels, Game1.cs:142-145), FL FR RL RR.
    /// </summary>
    public static readonly Vector2[] WheelOffsetsTrackPixels = WheelOffsetsSpritePixels
        .Select(p => p * CarModel.CarTextureScale)
        .ToArray();

    private readonly short[] _mask;

    public int Width { get; }
    public int Height { get; }

    /// <summary>obj_TrackMask.cs:16-59, from exact (unpremultiplied) RGBA pixels.</summary>
    public TrackMask(Image image)
    {
        Width = image.Width;   // obj_TrackMask.cs:30
        Height = image.Height; // obj_TrackMask.cs:31
        _mask = new short[Width * Height];
        byte[] px = image.Rgba;
        for (int i = 0; i < _mask.Length; i++)
        {
            byte r = px[i * 4], g = px[i * 4 + 1], b = px[i * 4 + 2], a = px[i * 4 + 3];
            if (a != 255) _mask[i] = 0;
            else if (r == 0 && g == 0 && b == 0) _mask[i] = Tarmac;      // obj_TrackMask.cs:37-41
            else if (r == 50 && g == 100 && b == 0) _mask[i] = Grass;    // obj_TrackMask.cs:42-46
            else if (r == 255 && g == 255 && b == 0) _mask[i] = Sand;    // obj_TrackMask.cs:47-51
            else _mask[i] = 0;                                           // obj_TrackMask.cs:52-56
        }
    }

    /// <summary>The surface at a track pixel; 0 outside the image (Car.cs:243-250).</summary>
    public short Surface(int x, int y)
    {
        if (x >= 0 && x < Width && y >= 0 && y < Height)
            return _mask[y * Width + x];
        return 0;
    }

    /// <summary>
    /// CalculateSurfaceUnderTyres, Car.cs:211-251: each wheel's sprite offset rotated by the body
    /// rotation (Car.cs:236), added to the car position in track px (Car.cs:238) and cast to int
    /// (Car.cs:240-241). Writes FL FR RL RR into <paramref name="into"/>.
    /// </summary>
    public void SurfaceUnderTyres(Vector2 carPositionPixels, float rotation, short[] into)
    {
        for (int t = 0; t < 4; t++)
        {
            Vector2 offset = CarFrame.Rotate(WheelOffsetsTrackPixels[t], rotation); // Car.cs:236
            Vector2 test = carPositionPixels + offset;                             // Car.cs:238
            int x = (int)test.X; // Car.cs:240 (saturates since .NET 9; out of range reads 0 anyway)
            int y = (int)test.Y; // Car.cs:241
            into[t] = Surface(x, y);
        }
    }
}
