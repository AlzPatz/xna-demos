using System.Numerics;

namespace XnaDemos.Host;

/// <summary>Where <c>--capture</c> frames go: &lt;dir&gt;/frame_&lt;step:D6&gt;.png. Runtime output only, never committed.</summary>
public static class CaptureFiles
{
    public static string PathFor(string dir, int step) => Path.Combine(dir, $"frame_{step:D6}.png");

    /// <summary>Encodes top-down RGBA bytes and writes them; returns the file path.</summary>
    public static string Write(string dir, int step, int width, int height, ReadOnlySpan<byte> rgba)
    {
        var path = PathFor(dir, step);
        File.WriteAllBytes(path, PngEncoder.Encode(width, height, rgba));
        return path;
    }

    /// <summary>
    /// Converts Yak2D readback pixels (normalised RGBA floats, X=R Y=G Z=B W=A, top-left first)
    /// to top-down RGBA bytes. Channels truncate (0.5 → 127); alpha is forced to 255 because the
    /// surface is opaque. Row order is kept as it is.
    /// </summary>
    public static byte[] ToRgbaBytes(Vector4[] pixels, int w, int h)
    {
        var rgba = new byte[w * h * 4];
        for (int k = 0; k < w * h; k++)
        {
            var v = pixels[k];
            rgba[k * 4 + 0] = (byte)Math.Clamp(v.X * 255f, 0, 255);
            rgba[k * 4 + 1] = (byte)Math.Clamp(v.Y * 255f, 0, 255);
            rgba[k * 4 + 2] = (byte)Math.Clamp(v.Z * 255f, 0, 255);
            rgba[k * 4 + 3] = 255; // the surface is opaque; force alpha
        }
        return rgba;
    }
}
