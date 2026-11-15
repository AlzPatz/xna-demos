using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using GameTest;

namespace BlackHolesAndAssSteriods.Tests;

public class PngEncoderTests
{
    private const int W = 3;
    private const int H = 2;

    private static byte[] Pixels()
    {
        var px = new byte[W * H * 4];
        for (int i = 0; i < px.Length; i++) px[i] = (byte)(i * 7 + 1);
        return px;
    }

    private static List<(string Type, byte[] Data, uint Crc)> Chunks(byte[] png)
    {
        var list = new List<(string, byte[], uint)>();
        int p = 8;
        while (p < png.Length)
        {
            int len = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(p, 4));
            string type = Encoding.ASCII.GetString(png, p + 4, 4);
            byte[] data = png.AsSpan(p + 8, len).ToArray();
            uint crc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(p + 8 + len, 4));
            list.Add((type, data, crc));
            p += 12 + len;
        }
        return list;
    }

    [Fact]
    public void SignatureAndSizeReadBackThroughTextureTable()
    {
        var png = PngEncoder.Encode(W, H, Pixels());
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.AsSpan(0, 8).ToArray());

        var dir = Directory.CreateTempSubdirectory("bhas-png-");
        try
        {
            var path = CaptureFiles.Write(dir.FullName, 60, W, H, Pixels());
            Assert.Equal(Path.Combine(dir.FullName, "frame_000060.png"), path);
            Assert.Equal(png, File.ReadAllBytes(path));
            Assert.Equal(new System.Numerics.Vector2(W, H), TextureTable.ReadPngSize(path));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void ChunksAreIhdrIdatIendWithValidCrcs()
    {
        var chunks = Chunks(PngEncoder.Encode(W, H, Pixels()));
        Assert.Equal(new[] { "IHDR", "IDAT", "IEND" }, chunks.Select(c => c.Type).ToArray());

        var ihdr = chunks[0].Data;
        Assert.Equal(13, ihdr.Length);
        Assert.Equal(8, ihdr[8]);  // bit depth
        Assert.Equal(6, ihdr[9]);  // RGBA
        Assert.Equal(0, ihdr[12]); // no interlace

        foreach (var (type, data, crc) in chunks)
        {
            var typeAndData = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
            Assert.Equal(PngEncoder.Crc32(typeAndData), crc);
        }
    }

    [Fact]
    public void Crc32MatchesStandardCheckValue() =>
        Assert.Equal(0xCBF43926u, PngEncoder.Crc32("123456789"u8));

    [Fact]
    public void IdatInflatesToFilterZeroRows()
    {
        var px = Pixels();
        var idat = Chunks(PngEncoder.Encode(W, H, px)).Single(c => c.Type == "IDAT").Data;

        using var z = new ZLibStream(new MemoryStream(idat), CompressionMode.Decompress);
        using var raw = new MemoryStream();
        z.CopyTo(raw);
        var bytes = raw.ToArray();

        int stride = W * 4;
        Assert.Equal(H * (1 + stride), bytes.Length);
        for (int y = 0; y < H; y++)
        {
            Assert.Equal(0, bytes[y * (1 + stride)]);
            Assert.Equal(px.AsSpan(y * stride, stride).ToArray(), bytes.AsSpan(y * (1 + stride) + 1, stride).ToArray());
        }
    }

    [Fact]
    public void ToRgbaBytesTruncatesAndForcesOpaqueAlpha()
    {
        var pixels = new[]
        {
            new System.Numerics.Vector4(1f, 0f, 0f, 1f),
            new System.Numerics.Vector4(0f, 0.5f, 1f, 0.2f),
        };
        // 0.5 * 255 = 127.5 truncates to 127; alpha 0.2 is forced to 255.
        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 127, 255, 255 }, CaptureFiles.ToRgbaBytes(pixels, 2, 1));
    }

    [Fact]
    public void WrongPixelCountThrows() =>
        Assert.Throws<ArgumentException>(() => PngEncoder.Encode(W, H, new byte[W * H * 4 - 1]));
}
