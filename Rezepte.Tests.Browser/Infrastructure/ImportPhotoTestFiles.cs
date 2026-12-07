using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Creates valid RGB PNG test files for the import file upload end-to-end tests without
/// depending on an image library. The large variant uses deterministic pseudo-noise pixels
/// so the compressed result stays in the multi-MiB range of a real photo upload instead of
/// collapsing to a few kilobytes like a uniform image would.
/// </summary>
public static class ImportPhotoTestFiles
{
    /// <summary>
    /// The file name of the standard large photo upload test file.
    /// </summary>
    public const string PhotoImportTestFileName = "photo-import-test.png";

    /// <summary>
    /// Creates a valid RGB PNG of 1280×960 pixels filled with deterministic pseudo-noise.
    /// The result is a few MiB large, matching a typical phone photo upload.
    /// </summary>
    /// <returns>The PNG file bytes.</returns>
    public static byte[] CreatePhotoPng()
    {
        return CreateNoisePng(1280, 960, seed: 20261205);
    }

    /// <summary>
    /// Creates a small valid RGB PNG (few kilobytes) for the smallest-transfer edge case.
    /// </summary>
    /// <returns>The PNG file bytes.</returns>
    public static byte[] CreateSmallPhotoPng()
    {
        return CreateNoisePng(48, 32, seed: 42);
    }

    private static byte[] CreateNoisePng(int width, int height, int seed)
    {
        var random = new Random(seed);
        var raw = new byte[height * ((width * 3) + 1)];
        for (var y = 0; y < height; y++)
        {
            var rowOffset = y * ((width * 3) + 1);
            raw[rowOffset] = 0; // filter type: none
            random.NextBytes(raw.AsSpan(rowOffset + 1, width * 3));
        }

        byte[] idat;
        using (var compressed = new MemoryStream())
        {
            using (var zlib = new ZLibStream(compressed, CompressionMode.Compress, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }

            idat = compressed.ToArray();
        }

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 2;  // color type: truecolor RGB
        ihdr[10] = 0; // compression method
        ihdr[11] = 0; // filter method
        ihdr[12] = 0; // interlace method

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        WritePngChunk(png, "IHDR", ihdr);
        WritePngChunk(png, "IDAT", idat);
        WritePngChunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void WritePngChunk(Stream stream, string type, byte[] data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        stream.Write(length);

        var typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        Span<byte> crc = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typeBytes, data));
        stream.Write(crc);
    }

    private static uint Crc32(byte[] type, byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (var b in type.Concat(data))
        {
            crc ^= b;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }

        return ~crc;
    }
}
