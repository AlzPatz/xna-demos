using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace XnaDemos.Tests;

/// <summary>
/// A second, test-only PNG decode path (no image library) to check StbImages against: parses the
/// chunks, inflates IDAT with ZLibStream, undoes filters 0-4 and expands every colour type to RGBA
/// the way stb_image does with 4 requested components (tRNS applied; 16-bit samples keep the high
/// byte; 1/2/4-bit grey scaled to 0-255; palette indices not scaled). Handles Adam7 too.
/// </summary>
public static class TestPngDecoder
{
    private static readonly byte[] Signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    // Adam7 passes: x start, y start, x step, y step.
    private static readonly (int X0, int Y0, int Dx, int Dy)[] Adam7 =
    {
        (0, 0, 8, 8), (4, 0, 8, 8), (0, 4, 4, 8), (2, 0, 4, 4), (0, 2, 2, 4), (1, 0, 2, 2), (0, 1, 1, 2),
    };

    public sealed record Header(int Width, int Height, int BitDepth, int ColourType, int Interlace);

    public static (Header Header, byte[] Rgba) Decode(string path)
    {
        var file = File.ReadAllBytes(path);
        if (file.Length < 8 || !file.AsSpan(0, 8).SequenceEqual(Signature))
            throw new InvalidDataException($"Not a PNG: {path}");

        Header? hdr = null;
        byte[]? palette = null;
        byte[]? trns = null;
        using var idat = new MemoryStream();

        int pos = 8;
        while (pos + 8 <= file.Length)
        {
            int len = checked((int)BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(pos, 4)));
            string type = Encoding.ASCII.GetString(file, pos + 4, 4);
            var data = file.AsSpan(pos + 8, len);
            pos += 12 + len; // length + type + data + CRC

            switch (type)
            {
                case "IHDR":
                    hdr = new Header(
                        (int)BinaryPrimitives.ReadUInt32BigEndian(data[0..4]),
                        (int)BinaryPrimitives.ReadUInt32BigEndian(data[4..8]),
                        data[8], data[9], data[12]);
                    if (data[10] != 0 || data[11] != 0)
                        throw new NotSupportedException($"Unknown compression/filter method in {path}");
                    break;
                case "PLTE":
                    palette = data.ToArray();
                    break;
                case "tRNS":
                    trns = data.ToArray();
                    break;
                case "IDAT":
                    idat.Write(data);
                    break;
            }
            if (type == "IEND") break;
        }

        if (hdr == null) throw new InvalidDataException($"No IHDR in {path}");
        int channels = hdr.ColourType switch
        {
            0 => 1,
            2 => 3,
            3 => 1,
            4 => 2,
            6 => 4,
            _ => throw new NotSupportedException($"Colour type {hdr.ColourType} in {path}"),
        };
        if (hdr.ColourType == 3 && palette == null) throw new InvalidDataException($"Palette PNG without PLTE: {path}");
        if (hdr.BitDepth is not (1 or 2 or 4 or 8 or 16))
            throw new NotSupportedException($"Bit depth {hdr.BitDepth} in {path}");

        byte[] raw;
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
        using (var outMs = new MemoryStream())
        {
            z.CopyTo(outMs);
            raw = outMs.ToArray();
        }

        var rgba = new byte[hdr.Width * hdr.Height * 4];
        int offset = 0;
        if (hdr.Interlace == 0)
        {
            DecodePass(raw, ref offset, hdr, channels, palette, trns, hdr.Width, hdr.Height, rgba, 0, 0, 1, 1);
        }
        else if (hdr.Interlace == 1)
        {
            foreach (var (x0, y0, dx, dy) in Adam7)
            {
                int pw = (hdr.Width - x0 + dx - 1) / dx;
                int ph = (hdr.Height - y0 + dy - 1) / dy;
                if (pw <= 0 || ph <= 0) continue;
                DecodePass(raw, ref offset, hdr, channels, palette, trns, pw, ph, rgba, x0, y0, dx, dy);
            }
        }
        else
        {
            throw new NotSupportedException($"Interlace method {hdr.Interlace} in {path}");
        }
        return (hdr, rgba);
    }

    private static void DecodePass(byte[] raw, ref int offset, Header hdr, int channels, byte[]? palette, byte[]? trns,
                                   int w, int h, byte[] rgba, int x0, int y0, int dx, int dy)
    {
        int bitsPerPixel = channels * hdr.BitDepth;
        int stride = (w * bitsPerPixel + 7) / 8;
        int bpp = Math.Max(1, bitsPerPixel / 8);
        var prev = new byte[stride];
        var cur = new byte[stride];

        for (int y = 0; y < h; y++)
        {
            if (offset + 1 + stride > raw.Length) throw new InvalidDataException("IDAT too short.");
            byte filter = raw[offset];
            Array.Copy(raw, offset + 1, cur, 0, stride);
            offset += 1 + stride;
            Unfilter(filter, cur, prev, bpp);

            for (int x = 0; x < w; x++)
            {
                int di = ((y0 + y * dy) * hdr.Width + (x0 + x * dx)) * 4;
                WritePixel(cur, x, hdr, channels, palette, trns, rgba, di);
            }
            (prev, cur) = (cur, prev);
        }
    }

    private static void Unfilter(byte filter, byte[] cur, byte[] prev, int bpp)
    {
        for (int i = 0; i < cur.Length; i++)
        {
            int a = i >= bpp ? cur[i - bpp] : 0;
            int b = prev[i];
            int c = i >= bpp ? prev[i - bpp] : 0;
            int add = filter switch
            {
                0 => 0,
                1 => a,
                2 => b,
                3 => (a + b) / 2,
                4 => Paeth(a, b, c),
                _ => throw new InvalidDataException($"Unknown filter type {filter}."),
            };
            cur[i] = (byte)(cur[i] + add);
        }
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc) return a;
        return pb <= pc ? b : c;
    }

    /// <summary>Raw sample s (channel ch) of pixel x in a row, at the image's bit depth.</summary>
    private static int Sample(byte[] row, int x, int ch, int channels, int depth)
    {
        int index = x * channels + ch;
        switch (depth)
        {
            case 8: return row[index];
            case 16: return (row[index * 2] << 8) | row[index * 2 + 1];
            default:
                int bit = index * depth;
                int shift = 8 - depth - (bit & 7);
                return (row[bit >> 3] >> shift) & ((1 << depth) - 1);
        }
    }

    /// <summary>Raw sample to 8 bits as stb does: 16-bit keeps the high byte; low-depth grey scales up.</summary>
    private static byte To8(int sample, int depth) => depth switch
    {
        16 => (byte)(sample >> 8),
        8 => (byte)sample,
        _ => (byte)(sample * (255 / ((1 << depth) - 1))),
    };

    private static void WritePixel(byte[] row, int x, Header hdr, int channels, byte[]? palette, byte[]? trns, byte[] rgba, int di)
    {
        int d = hdr.BitDepth;
        switch (hdr.ColourType)
        {
            case 0:
            {
                int g = Sample(row, x, 0, 1, d);
                byte v = To8(g, d);
                bool clear = trns is { Length: >= 2 } && g == ((trns[0] << 8) | trns[1]);
                rgba[di] = v; rgba[di + 1] = v; rgba[di + 2] = v; rgba[di + 3] = clear ? (byte)0 : (byte)255;
                break;
            }
            case 2:
            {
                int r = Sample(row, x, 0, 3, d), g = Sample(row, x, 1, 3, d), b = Sample(row, x, 2, 3, d);
                bool clear = trns is { Length: >= 6 }
                             && r == ((trns[0] << 8) | trns[1]) && g == ((trns[2] << 8) | trns[3]) && b == ((trns[4] << 8) | trns[5]);
                rgba[di] = To8(r, d); rgba[di + 1] = To8(g, d); rgba[di + 2] = To8(b, d); rgba[di + 3] = clear ? (byte)0 : (byte)255;
                break;
            }
            case 3:
            {
                int i = Sample(row, x, 0, 1, d);
                if (i * 3 + 2 >= palette!.Length) throw new InvalidDataException($"Palette index {i} out of range.");
                rgba[di] = palette[i * 3]; rgba[di + 1] = palette[i * 3 + 1]; rgba[di + 2] = palette[i * 3 + 2];
                rgba[di + 3] = trns != null && i < trns.Length ? trns[i] : (byte)255;
                break;
            }
            case 4:
            {
                byte g = To8(Sample(row, x, 0, 2, d), d);
                rgba[di] = g; rgba[di + 1] = g; rgba[di + 2] = g; rgba[di + 3] = To8(Sample(row, x, 1, 2, d), d);
                break;
            }
            case 6:
                rgba[di] = To8(Sample(row, x, 0, 4, d), d);
                rgba[di + 1] = To8(Sample(row, x, 1, 4, d), d);
                rgba[di + 2] = To8(Sample(row, x, 2, 4, d), d);
                rgba[di + 3] = To8(Sample(row, x, 3, 4, d), d);
                break;
        }
    }
}
