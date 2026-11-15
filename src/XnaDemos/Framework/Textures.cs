using System.Buffers.Binary;
using StbImageSharp;

namespace XnaDemos.Framework;

/// <summary>A texture's name and pixel size, known without a GPU.</summary>
public interface ITexture
{
    /// <summary>For assets: the path relative to assets/ without extension, e.g. "GrappleGranny/menuscreen".</summary>
    string Name { get; }
    int Width { get; }
    int Height { get; }
}

/// <summary>A CPU-updated texture; the host re-uploads it whenever <see cref="Version"/> changes.</summary>
public interface IDynamicTexture : ITexture
{
    /// <summary>Width*Height*4 bytes, R G B A, rows top to bottom.</summary>
    byte[] Pixels { get; }
    int Version { get; }
    void SetPixels(byte[] rgba);
}

public interface ITextures
{
    /// <summary>A PNG under assets/, path without extension (e.g. "GrappleGranny/menuscreen").</summary>
    ITexture Get(string assetPath);
    IDynamicTexture CreateDynamic(string name, int width, int height);
}

/// <summary>An image decoded on the CPU: width*height*4 bytes, R G B A, rows top to bottom.</summary>
public sealed record Image(int Width, int Height, byte[] Rgba)
{
    public Colour GetPixel(int x, int y)
    {
        int i = (y * Width + x) * 4;
        return new Colour(Rgba[i], Rgba[i + 1], Rgba[i + 2], Rgba[i + 3]);
    }
}

public interface IImages
{
    /// <summary>A PNG under assets/, path without extension, decoded exactly (no premultiply).</summary>
    Image LoadPixels(string assetPath);
}

internal sealed record AssetTexture(string Name, int Width, int Height) : ITexture;

public sealed class DynamicTexture : IDynamicTexture
{
    public DynamicTexture(string name, int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        Name = name;
        Width = width;
        Height = height;
        Pixels = new byte[width * height * 4];
    }

    public string Name { get; }
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
    public int Version { get; private set; }

    public void SetPixels(byte[] rgba)
    {
        if (rgba.Length != Pixels.Length)
            throw new ArgumentException($"Expected {Pixels.Length} RGBA bytes, got {rgba.Length}.", nameof(rgba));
        Buffer.BlockCopy(rgba, 0, Pixels, 0, Pixels.Length);
        Version++;
    }
}

/// <summary>
/// Resolves &lt;baseDir&gt;/assets/&lt;assetPath&gt;.png and reads its size from the PNG header; cached.
/// The host loads the pixels onto the GPU itself.
/// </summary>
public sealed class AssetTextures : ITextures
{
    private readonly string _baseDir;
    private readonly Dictionary<string, ITexture> _cache = new(StringComparer.Ordinal);

    public AssetTextures(string baseDir)
    {
        _baseDir = baseDir;
    }

    public static string PathFor(string baseDir, string assetPath) =>
        Path.Combine(baseDir, "assets", assetPath.Replace('\\', '/') + ".png");

    public ITexture Get(string assetPath)
    {
        if (_cache.TryGetValue(assetPath, out var t)) return t;
        var (w, h) = ReadPngSize(PathFor(_baseDir, assetPath));
        t = new AssetTexture(assetPath, w, h);
        _cache[assetPath] = t;
        return t;
    }

    public IDynamicTexture CreateDynamic(string name, int width, int height) => new DynamicTexture(name, width, height);

    /// <summary>Width and height from the IHDR chunk: big-endian at bytes 16-19 and 20-23.</summary>
    public static (int Width, int Height) ReadPngSize(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"Texture not found: {path}", path);
        Span<byte> head = stackalloc byte[24];
        using (var s = File.OpenRead(path))
        {
            if (s.ReadAtLeast(head, 24, throwOnEndOfStream: false) < 24)
                throw new InvalidDataException($"Not a PNG (too short): {path}");
        }
        if (head[0] != 0x89 || head[1] != (byte)'P' || head[2] != (byte)'N' || head[3] != (byte)'G'
            || head[12] != (byte)'I' || head[13] != (byte)'H' || head[14] != (byte)'D' || head[15] != (byte)'R')
            throw new InvalidDataException($"Not a PNG: {path}");
        return ((int)BinaryPrimitives.ReadUInt32BigEndian(head[16..20]), (int)BinaryPrimitives.ReadUInt32BigEndian(head[20..24]));
    }
}

/// <summary>Decodes &lt;baseDir&gt;/assets/&lt;assetPath&gt;.png with StbImageSharp to RGBA, untouched.</summary>
public sealed class StbImages : IImages
{
    private readonly string _baseDir;

    public StbImages(string baseDir)
    {
        _baseDir = baseDir;
    }

    public Image LoadPixels(string assetPath)
    {
        var path = AssetTextures.PathFor(_baseDir, assetPath);
        if (!File.Exists(path)) throw new FileNotFoundException($"Image not found: {path}", path);
        using var stream = File.OpenRead(path);
        var result = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        return new Image(result.Width, result.Height, result.Data);
    }
}
